import Cocoa
import AmharicKeyboardCore

/// Manages the macOS Menu Bar status item (NSStatusBar) with mode badge and dropdown menu.
public final class StatusBarController: NSObject {
    private let statusItem: NSStatusItem
    private let menu = NSMenu()

    private let englishItem: NSMenuItem
    private let amharicItem: NSMenuItem
    private let unicodeItem: NSMenuItem
    private let accessibilityItem: NSMenuItem

    public var onSelectMode: ((KeyboardMode) -> Void)?
    public var onOpenGuide: (() -> Void)?
    public var onOpenManual: (() -> Void)?
    public var onRequestAccessibility: (() -> Void)?
    public var onQuit: (() -> Void)?

    public override init() {
        self.statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)

        self.englishItem = NSMenuItem(title: "Off (English)", action: nil, keyEquivalent: "")
        self.amharicItem = NSMenuItem(title: "Amharic Keyboard (⌃⌥A)", action: nil, keyEquivalent: "")
        self.unicodeItem = NSMenuItem(title: "Unicode — All Languages (⌃⌥Y)", action: nil, keyEquivalent: "")
        self.accessibilityItem = NSMenuItem(title: "Grant Accessibility Permission…", action: nil, keyEquivalent: "")

        super.init()

        englishItem.target = self
        englishItem.action = #selector(selectEnglish)

        amharicItem.target = self
        amharicItem.action = #selector(selectAmharic)

        unicodeItem.target = self
        unicodeItem.action = #selector(selectUnicode)

        accessibilityItem.target = self
        accessibilityItem.action = #selector(requestAccessibility)

        let guideItem = NSMenuItem(title: "Open Typing Guide & Test Pad…", action: #selector(openGuide), keyEquivalent: "g")
        guideItem.target = self

        let manualItem = NSMenuItem(title: "Open User Manual (PDF)", action: #selector(openManual), keyEquivalent: "")
        manualItem.target = self

        let quitItem = NSMenuItem(title: "Quit Amharic Phonetic Keyboard", action: #selector(quitApp), keyEquivalent: "q")
        quitItem.target = self

        menu.addItem(englishItem)
        menu.addItem(amharicItem)
        menu.addItem(unicodeItem)
        menu.addItem(NSMenuItem.separator())
        menu.addItem(guideItem)
        menu.addItem(manualItem)
        menu.addItem(accessibilityItem)
        menu.addItem(NSMenuItem.separator())
        menu.addItem(quitItem)

        statusItem.menu = menu
        update(mode: .amharic, accessibilityGranted: true)
    }

    public func update(mode: KeyboardMode, accessibilityGranted: Bool) {
        englishItem.state = (mode == .english) ? .on : .off
        amharicItem.state = (mode == .amharic) ? .on : .off
        unicodeItem.state = (mode == .unicode) ? .on : .off

        accessibilityItem.isHidden = accessibilityGranted

        if let button = statusItem.button {
            button.image = Self.renderBadgeImage(for: mode)
            button.imagePosition = .imageOnly
            button.toolTip = {
                switch mode {
                case .english: return "Amharic Phonetic Keyboard — Off (English)"
                case .amharic: return "Amharic Phonetic Keyboard — Amharic Active (⌃⌥A)"
                case .unicode: return "Amharic Phonetic Keyboard — Unicode All Languages (⌃⌥Y)"
                }
            }()
        }
    }

    private static func renderBadgeImage(for mode: KeyboardMode) -> NSImage {
        let size = NSSize(width: 24, height: 18)
        let image = NSImage(size: size, flipped: false) { rect in
            let bgColor: NSColor
            switch mode {
            case .english:
                bgColor = NSColor(calibratedRed: 0.28, green: 0.33, blue: 0.41, alpha: 1.0)
            case .amharic:
                bgColor = NSColor(calibratedRed: 0.11, green: 0.31, blue: 0.85, alpha: 1.0)
            case .unicode:
                bgColor = NSColor(calibratedRed: 0.06, green: 0.46, blue: 0.43, alpha: 1.0)
            }

            let pillRect = rect.insetBy(dx: 1, dy: 1)
            let path = NSBezierPath(roundedRect: pillRect, xRadius: 4.5, yRadius: 4.5)
            bgColor.setFill()
            path.fill()

            let fontSize: CGFloat = (mode == .amharic) ? 13.0 : 10.5
            let font = NSFont.systemFont(ofSize: fontSize, weight: .bold)
            let attrs: [NSAttributedString.Key: Any] = [
                .font: font,
                .foregroundColor: NSColor.white
            ]

            let attrString = NSAttributedString(string: mode.badgeText, attributes: attrs)
            let textSize = attrString.size()
            let drawRect = NSRect(
                x: (rect.width - textSize.width) / 2.0,
                y: (rect.height - textSize.height) / 2.0 - 0.5,
                width: textSize.width,
                height: textSize.height
            )
            attrString.draw(in: drawRect)
            return true
        }
        image.isTemplate = false
        return image
    }

    @objc private func selectEnglish() { onSelectMode?(.english) }
    @objc private func selectAmharic() { onSelectMode?(.amharic) }
    @objc private func selectUnicode() { onSelectMode?(.unicode) }
    @objc private func openGuide() { onOpenGuide?() }
    @objc private func openManual() { onOpenManual?() }
    @objc private func requestAccessibility() { onRequestAccessibility?() }
    @objc private func quitApp() { onQuit?() }
}
