import Foundation

/// Active keyboard translation mode.
public enum KeyboardMode: String, CaseIterable, Sendable {
    /// Pass-through normal English / OS keyboard input.
    case english
    /// Strict Amharic-only phonetic mapping (PDF Pages 1-3).
    case amharic
    /// Extended Ethiopic Unicode mapping for all languages (PDF Pages 4-6).
    case unicode

    public var title: String {
        switch self {
        case .english: return "Off (English)"
        case .amharic: return "Amharic Keyboard"
        case .unicode: return "Unicode (All Languages)"
        }
    }

    public var badgeText: String {
        switch self {
        case .english: return "EN"
        case .amharic: return "አ"
        case .unicode: return "ሀ+"
        }
    }

    public var subtitle: String {
        switch self {
        case .english: return "Normal macOS typing"
        case .amharic: return "Ctrl + Option + A  •  Pages 1–3"
        case .unicode: return "Ctrl + Option + Y  •  Pages 4–6"
        }
    }
}
