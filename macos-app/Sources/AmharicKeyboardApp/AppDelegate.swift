import Cocoa
import Combine
import SwiftUI
import AmharicKeyboardCore

public final class AppDelegate: NSObject, NSApplicationDelegate, NSWindowDelegate {
    private var stateMachine: PhoneticStateMachine!
    private var hookService: KeyboardHookService!
    private var hotkeyService: GlobalHotkeyService!
    private var statusBarController: StatusBarController!
    private var viewModel: AppViewModel!
    private var guideWindow: NSWindow?
    private var cancellables: Set<AnyCancellable> = []

    public func applicationDidFinishLaunching(_ notification: Notification) {
        if let bundleID = Bundle.main.bundleIdentifier {
            let running = NSRunningApplication.runningApplications(withBundleIdentifier: bundleID)
            if running.count > 1 {
                let alert = NSAlert()
                alert.messageText = "Amharic Phonetic Keyboard is already running"
                alert.informativeText = "Look for the አ / EN icon in your macOS Menu Bar at the top-right of your screen."
                alert.runModal()
                NSApp.terminate(nil)
                return
            }
        }

        let config: MappingConfig
        do {
            config = try MappingLoader.loadBundled()
        } catch {
            let alert = NSAlert()
            alert.alertStyle = .critical
            alert.messageText = "Failed to load phonetic mappings"
            alert.informativeText = error.localizedDescription
            alert.runModal()
            NSApp.terminate(nil)
            return
        }

        stateMachine = PhoneticStateMachine(config: config)
        stateMachine.mode = .amharic

        viewModel = AppViewModel(config: config)
        viewModel.currentMode = .amharic

        hookService = KeyboardHookService(stateMachine: stateMachine)
        hookService.$isAccessibilityGranted
            .receive(on: DispatchQueue.main)
            .sink { [weak self] granted in
                guard let self else { return }
                self.viewModel.isAccessibilityGranted = granted
                self.statusBarController.update(mode: self.stateMachine.mode, accessibilityGranted: granted)
            }
            .store(in: &cancellables)

        hookService.$isTapActive
            .receive(on: DispatchQueue.main)
            .sink { [weak self] active in
                self?.viewModel.isTapActive = active
            }
            .store(in: &cancellables)

        hotkeyService = GlobalHotkeyService()
        hotkeyService.onToggleAmharic = { [weak self] in
            guard let self else { return }
            let next: KeyboardMode = (self.stateMachine.mode == .amharic) ? .english : .amharic
            self.setMode(next)
        }
        hotkeyService.onToggleUnicode = { [weak self] in
            guard let self else { return }
            let next: KeyboardMode = (self.stateMachine.mode == .unicode) ? .english : .unicode
            self.setMode(next)
        }

        if !hotkeyService.amharicHotkeyRegistered || !hotkeyService.unicodeHotkeyRegistered {
            var failed: [String] = []
            if !hotkeyService.amharicHotkeyRegistered { failed.append("Ctrl+Option+A") }
            if !hotkeyService.unicodeHotkeyRegistered { failed.append("Ctrl+Option+Y") }
            viewModel.hotkeyWarning = "Global hotkey in use: \(failed.joined(separator: ", "))"
        }

        statusBarController = StatusBarController()
        statusBarController.onSelectMode = { [weak self] mode in self?.setMode(mode) }
        statusBarController.onOpenGuide = { [weak self] in self?.showGuideWindow() }
        statusBarController.onOpenManual = { [weak self] in self?.openUserManualPDF() }
        statusBarController.onRequestAccessibility = { [weak self] in self?.hookService.promptForAccessibility() }
        statusBarController.onQuit = { NSApp.terminate(nil) }

        viewModel.onSelectMode = { [weak self] mode in self?.setMode(mode) }
        viewModel.onRequestAccessibility = { [weak self] in self?.hookService.promptForAccessibility() }
        viewModel.onRefreshAccessibility = { [weak self] in self?.hookService.refreshStatusAndInstallIfReady() }
        viewModel.onOpenManual = { [weak self] in self?.openUserManualPDF() }

        hookService.start()
        statusBarController.update(mode: stateMachine.mode, accessibilityGranted: hookService.isAccessibilityGranted)

        setupMainMenu()
        showGuideWindow()

        if !hookService.isAccessibilityGranted {
            hookService.promptForAccessibility()
        }
    }

    public func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        if !flag {
            showGuideWindow()
        }
        return true
    }

    public func applicationWillTerminate(_ notification: Notification) {
        hookService?.stop()
        hotkeyService?.unregisterAll()
    }

    private func setMode(_ mode: KeyboardMode) {
        stateMachine.mode = mode
        viewModel.currentMode = mode
        statusBarController.update(mode: mode, accessibilityGranted: hookService.isAccessibilityGranted)
    }

    private func showGuideWindow() {
        NSApp.setActivationPolicy(.regular)

        if guideWindow == nil {
            let hostingController = NSHostingController(rootView: MainWindowView(viewModel: viewModel))
            let window = NSWindow(contentViewController: hostingController)
            window.title = "Amharic Phonetic Keyboard — by yefoni"
            window.styleMask = [.titled, .closable, .miniaturizable, .resizable]
            window.setContentSize(NSSize(width: 960, height: 680))
            window.center()
            window.isReleasedWhenClosed = false
            window.delegate = self
            guideWindow = window
        }

        guideWindow?.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
    }

    public func windowWillClose(_ notification: Notification) {
        if let closed = notification.object as? NSWindow, closed === guideWindow {
            NSApp.setActivationPolicy(.accessory)
        }
    }

    @objc private func openUserManualPDF() {
        if let url = Bundle.main.url(forResource: "AmharicKeyboard_User_Manual", withExtension: "pdf") {
            NSWorkspace.shared.open(url)
            return
        }

        let alert = NSAlert()
        alert.messageText = "User Manual Not Found"
        alert.informativeText = "AmharicKeyboard_User_Manual.pdf was not bundled inside the application resources."
        alert.runModal()
    }

    @objc private func openGuideFromMenu() {
        showGuideWindow()
    }

    private func setupMainMenu() {
        let mainMenu = NSMenu()

        let appMenuItem = NSMenuItem()
        mainMenu.addItem(appMenuItem)
        let appMenu = NSMenu()
        let guideMenuItem = NSMenuItem(title: "Open Typing Guide & Test Pad", action: #selector(openGuideFromMenu), keyEquivalent: "g")
        guideMenuItem.target = self
        appMenu.addItem(guideMenuItem)
        appMenu.addItem(NSMenuItem.separator())
        appMenu.addItem(NSMenuItem(title: "Hide Window to Menu Bar", action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w"))
        appMenu.addItem(NSMenuItem(title: "Quit Amharic Phonetic Keyboard", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q"))
        appMenuItem.submenu = appMenu

        let editMenuItem = NSMenuItem()
        mainMenu.addItem(editMenuItem)
        let editMenu = NSMenu(title: "Edit")
        editMenu.addItem(NSMenuItem(title: "Undo", action: Selector(("undo:")), keyEquivalent: "z"))
        editMenu.addItem(NSMenuItem(title: "Redo", action: Selector(("redo:")), keyEquivalent: "Z"))
        editMenu.addItem(NSMenuItem.separator())
        editMenu.addItem(NSMenuItem(title: "Cut", action: #selector(NSText.cut(_:)), keyEquivalent: "x"))
        editMenu.addItem(NSMenuItem(title: "Copy", action: #selector(NSText.copy(_:)), keyEquivalent: "c"))
        editMenu.addItem(NSMenuItem(title: "Paste", action: #selector(NSText.paste(_:)), keyEquivalent: "v"))
        editMenu.addItem(NSMenuItem(title: "Select All", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a"))
        editMenuItem.submenu = editMenu

        let helpMenuItem = NSMenuItem()
        mainMenu.addItem(helpMenuItem)
        let helpMenu = NSMenu(title: "Help")
        let manualItem = NSMenuItem(title: "Amharic Phonetic Keyboard User Manual (PDF)", action: #selector(openUserManualPDF), keyEquivalent: "?")
        manualItem.target = self
        helpMenu.addItem(manualItem)
        helpMenuItem.submenu = helpMenu

        NSApp.mainMenu = mainMenu
    }
}
