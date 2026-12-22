import ApplicationServices
import Carbon
import Cocoa
import Combine
import AmharicKeyboardCore

/// Manages the system-wide macOS CGEventTap keyboard hook, Unicode text injection,
/// Accessibility permission checks, and automatic state resets.
public final class KeyboardHookService: ObservableObject {
    public static let injectedMagicTag: Int64 = 0x414D4841 // "AMHA"

    @Published public private(set) var isAccessibilityGranted: Bool = false
    @Published public private(set) var isTapActive: Bool = false

    private let stateMachine: PhoneticStateMachine
    private var eventTap: CFMachPort?
    private var runLoopSource: CFRunLoopSource?
    private var permissionPollTimer: Timer?
    private var workspaceObserver: NSObjectProtocol?

    public init(stateMachine: PhoneticStateMachine) {
        self.stateMachine = stateMachine
        self.isAccessibilityGranted = AXIsProcessTrusted()

        workspaceObserver = NSWorkspace.shared.notificationCenter.addObserver(
            forName: NSWorkspace.didActivateApplicationNotification,
            object: nil,
            queue: .main
        ) { [weak self] _ in
            self?.stateMachine.reset()
        }
    }

    deinit {
        stop()
        if let observer = workspaceObserver {
            NSWorkspace.shared.notificationCenter.removeObserver(observer)
        }
    }

    /// Starts the global event tap if Accessibility permission is granted, or polls until granted.
    public func start() {
        refreshStatusAndInstallIfReady()
        if !isTapActive {
            startPermissionPolling()
        }
    }

    public func stop() {
        permissionPollTimer?.invalidate()
        permissionPollTimer = nil

        if let source = runLoopSource {
            CFRunLoopRemoveSource(CFRunLoopGetMain(), source, .commonModes)
            runLoopSource = nil
        }

        if let tap = eventTap {
            CGEvent.tapEnable(tap: tap, enable: false)
            CFMachPortInvalidate(tap)
            eventTap = nil
        }

        isTapActive = false
    }

    /// Prompts macOS to show the Accessibility permission dialog and opens Privacy & Security settings.
    public func promptForAccessibility() {
        let options = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true] as CFDictionary
        _ = AXIsProcessTrustedWithOptions(options)

        if let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility") {
            NSWorkspace.shared.open(url)
        }

        refreshStatusAndInstallIfReady()
        if !isTapActive {
            startPermissionPolling()
        }
    }

    public func refreshStatusAndInstallIfReady() {
        let trusted = AXIsProcessTrusted()
        isAccessibilityGranted = trusted

        if trusted && eventTap == nil {
            installEventTap()
        }
    }

    private func startPermissionPolling() {
        permissionPollTimer?.invalidate()
        permissionPollTimer = Timer.scheduledTimer(withTimeInterval: 1.5, repeats: true) { [weak self] timer in
            guard let self else {
                timer.invalidate()
                return
            }
            self.refreshStatusAndInstallIfReady()
            if self.isTapActive {
                timer.invalidate()
                self.permissionPollTimer = nil
            }
        }
    }

    private func installEventTap() {
        let mask: CGEventMask =
            (1 << CGEventType.keyDown.rawValue) |
            (1 << CGEventType.leftMouseDown.rawValue) |
            (1 << CGEventType.rightMouseDown.rawValue) |
            (1 << CGEventType.otherMouseDown.rawValue)

        let userInfo = Unmanaged.passUnretained(self).toOpaque()

        guard let tap = CGEvent.tapCreate(
            tap: .cgSessionEventTap,
            place: .headInsertEventTap,
            options: .defaultTap,
            eventsOfInterest: mask,
            callback: { proxy, type, event, refcon -> Unmanaged<CGEvent>? in
                guard let refcon else {
                    return Unmanaged.passUnretained(event)
                }
                let service = Unmanaged<KeyboardHookService>.fromOpaque(refcon).takeUnretainedValue()
                return service.handleEvent(proxy: proxy, type: type, event: event)
            },
            userInfo: userInfo
        ) else {
            isTapActive = false
            return
        }

        let source = CFMachPortCreateRunLoopSource(kCFAllocatorDefault, tap, 0)
        CFRunLoopAddSource(CFRunLoopGetMain(), source, .commonModes)
        CGEvent.tapEnable(tap: tap, enable: true)

        self.eventTap = tap
        self.runLoopSource = source
        self.isTapActive = true
    }

    private func handleEvent(
        proxy: CGEventTapProxy,
        type: CGEventType,
        event: CGEvent
    ) -> Unmanaged<CGEvent>? {
        if type == .tapDisabledByTimeout || type == .tapDisabledByUserInput {
            if let tap = eventTap {
                CGEvent.tapEnable(tap: tap, enable: true)
            }
            return Unmanaged.passUnretained(event)
        }

        if type == .leftMouseDown || type == .rightMouseDown || type == .otherMouseDown {
            stateMachine.reset()
            return Unmanaged.passUnretained(event)
        }

        guard type == .keyDown else {
            return Unmanaged.passUnretained(event)
        }

        // Ignore synthetic events injected by our own injector to prevent recursion loops.
        if event.getIntegerValueField(.eventSourceUserData) == Self.injectedMagicTag {
            return Unmanaged.passUnretained(event)
        }

        if stateMachine.mode == .english {
            return Unmanaged.passUnretained(event)
        }

        // Pass through OS shortcuts (Control / Command / Option) and reset any pending syllable state.
        let flags = event.flags
        if flags.contains(.maskControl) || flags.contains(.maskCommand) || flags.contains(.maskAlternate) {
            stateMachine.reset()
            return Unmanaged.passUnretained(event)
        }

        // Reset state on editing/navigation keys (Delete, ForwardDelete, Return, Tab, Esc, Arrows, Home/End, PageUp/Down).
        let keyCode = Int(event.getIntegerValueField(.keyboardEventKeycode))
        if Self.isStateResetKeyCode(keyCode) {
            stateMachine.reset()
            return Unmanaged.passUnretained(event)
        }

        guard let ch = Self.extractSingleCharacter(from: event) else {
            return Unmanaged.passUnretained(event)
        }

        let action = stateMachine.processKey(ch)
        guard action.handled else {
            return Unmanaged.passUnretained(event)
        }

        Self.injectReplacement(backspaces: action.backspaces, text: action.outputText)
        return nil
    }

    private static func extractSingleCharacter(from event: CGEvent) -> Character? {
        var length = 0
        var buffer = [UniChar](repeating: 0, count: 8)
        event.keyboardGetUnicodeString(
            maxStringLength: buffer.count,
            actualStringLength: &length,
            unicodeString: &buffer
        )

        guard length == 1, let scalar = UnicodeScalar(buffer[0]) else {
            return nil
        }

        let ch = Character(scalar)
        if ch.unicodeScalars.allSatisfy({ CharacterSet.controlCharacters.contains($0) }) {
            return nil
        }
        return ch
    }

    private static func injectReplacement(backspaces: Int, text: String) {
        let source = CGEventSource(stateID: .hidSystemState)

        for _ in 0..<max(0, backspaces) {
            if let down = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(kVK_Delete), keyDown: true) {
                down.flags = []
                down.setIntegerValueField(.eventSourceUserData, value: injectedMagicTag)
                down.post(tap: .cgSessionEventTap)
            }
            if let up = CGEvent(keyboardEventSource: source, virtualKey: CGKeyCode(kVK_Delete), keyDown: false) {
                up.flags = []
                up.setIntegerValueField(.eventSourceUserData, value: injectedMagicTag)
                up.post(tap: .cgSessionEventTap)
            }
        }

        guard !text.isEmpty else { return }

        let utf16 = Array(text.utf16)
        if let down = CGEvent(keyboardEventSource: source, virtualKey: 0, keyDown: true) {
            down.flags = []
            down.setIntegerValueField(.eventSourceUserData, value: injectedMagicTag)
            down.keyboardSetUnicodeString(stringLength: utf16.count, unicodeString: utf16)
            down.post(tap: .cgSessionEventTap)
        }
        if let up = CGEvent(keyboardEventSource: source, virtualKey: 0, keyDown: false) {
            up.flags = []
            up.setIntegerValueField(.eventSourceUserData, value: injectedMagicTag)
            up.keyboardSetUnicodeString(stringLength: utf16.count, unicodeString: utf16)
            up.post(tap: .cgSessionEventTap)
        }
    }

    private static func isStateResetKeyCode(_ keyCode: Int) -> Bool {
        switch keyCode {
        case kVK_Delete,
             kVK_ForwardDelete,
             kVK_Return,
             kVK_ANSI_KeypadEnter,
             kVK_Tab,
             kVK_Escape,
             kVK_Home,
             kVK_End,
             kVK_PageUp,
             kVK_PageDown,
             kVK_LeftArrow,
             kVK_RightArrow,
             kVK_DownArrow,
             kVK_UpArrow:
            return true
        default:
            return false
        }
    }
}
