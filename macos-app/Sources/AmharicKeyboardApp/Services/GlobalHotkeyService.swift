import Carbon
import Foundation

/// Registers global Carbon hotkeys: Ctrl+Option+A (Amharic <-> Off) and Ctrl+Option+Y (Unicode <-> Off).
public final class GlobalHotkeyService {
    private static let hotkeySignature: OSType = 0x414D4841 // "AMHA"
    private static let amharicHotkeyID: UInt32 = 1
    private static let unicodeHotkeyID: UInt32 = 2

    private var amharicHotKeyRef: EventHotKeyRef?
    private var unicodeHotKeyRef: EventHotKeyRef?
    private var eventHandlerRef: EventHandlerRef?

    public var onToggleAmharic: (() -> Void)?
    public var onToggleUnicode: (() -> Void)?

    public private(set) var amharicHotkeyRegistered: Bool = false
    public private(set) var unicodeHotkeyRegistered: Bool = false

    public init() {
        installHandlerAndRegister()
    }

    deinit {
        unregisterAll()
    }

    private func installHandlerAndRegister() {
        var eventSpec = EventTypeSpec(
            eventClass: OSType(kEventClassKeyboard),
            eventKind: UInt32(kEventHotKeyPressed)
        )

        let userData = Unmanaged.passUnretained(self).toOpaque()
        let status = InstallEventHandler(
            GetApplicationEventTarget(),
            { _, event, userData -> OSStatus in
                guard let event, let userData else { return noErr }
                var hotKeyID = EventHotKeyID()
                let err = GetEventParameter(
                    event,
                    EventParamName(kEventParamDirectObject),
                    EventParamType(typeEventHotKeyID),
                    nil,
                    MemoryLayout<EventHotKeyID>.size,
                    nil,
                    &hotKeyID
                )
                guard err == noErr else { return err }

                let service = Unmanaged<GlobalHotkeyService>.fromOpaque(userData).takeUnretainedValue()
                DispatchQueue.main.async {
                    if hotKeyID.id == GlobalHotkeyService.amharicHotkeyID {
                        service.onToggleAmharic?()
                    } else if hotKeyID.id == GlobalHotkeyService.unicodeHotkeyID {
                        service.onToggleUnicode?()
                    }
                }
                return noErr
            },
            1,
            &eventSpec,
            userData,
            &eventHandlerRef
        )

        guard status == noErr else { return }

        let modifiers = UInt32(controlKey | optionKey)

        let amharicID = EventHotKeyID(signature: Self.hotkeySignature, id: Self.amharicHotkeyID)
        let amharicStatus = RegisterEventHotKey(
            UInt32(kVK_ANSI_A),
            modifiers,
            amharicID,
            GetApplicationEventTarget(),
            0,
            &amharicHotKeyRef
        )
        amharicHotkeyRegistered = (amharicStatus == noErr)

        let unicodeID = EventHotKeyID(signature: Self.hotkeySignature, id: Self.unicodeHotkeyID)
        let unicodeStatus = RegisterEventHotKey(
            UInt32(kVK_ANSI_Y),
            modifiers,
            unicodeID,
            GetApplicationEventTarget(),
            0,
            &unicodeHotKeyRef
        )
        unicodeHotkeyRegistered = (unicodeStatus == noErr)
    }

    public func unregisterAll() {
        if let ref = amharicHotKeyRef {
            UnregisterEventHotKey(ref)
            amharicHotKeyRef = nil
        }
        if let ref = unicodeHotKeyRef {
            UnregisterEventHotKey(ref)
            unicodeHotKeyRef = nil
        }
        if let handler = eventHandlerRef {
            RemoveEventHandler(handler)
            eventHandlerRef = nil
        }
    }
}
