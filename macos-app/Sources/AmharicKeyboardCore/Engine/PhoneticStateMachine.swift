import Foundation

/// Result of processing a single printable character through the phonetic state machine.
public struct KeyAction: Equatable, Sendable {
    public let handled: Bool
    /// Number of UTF-16 code units (Delete presses) to remove before injecting outputText.
    public let backspaces: Int
    public let outputText: String

    public init(handled: Bool, backspaces: Int, outputText: String) {
        self.handled = handled
        self.backspaces = backspaces
        self.outputText = outputText
    }
}

/// Thread-safe trie-based deterministic state machine implementing live phonetic replacement.
public final class PhoneticStateMachine {
    private final class TrieNode {
        var children: [Character: TrieNode] = [:]
        var output: String?
    }

    private let amharicRoot: TrieNode
    private let unicodeRoot: TrieNode
    private let lock = NSLock()

    private var _mode: KeyboardMode = .amharic
    private var currentNode: TrieNode
    private var lastOutputLength: Int = 0

    public init(config: MappingConfig) {
        self.amharicRoot = Self.buildTrie(MappingLoader.enumerateMappings(config: config, mode: .amharic))
        self.unicodeRoot = Self.buildTrie(MappingLoader.enumerateMappings(config: config, mode: .unicode))
        self.currentNode = self.amharicRoot
    }

    public var mode: KeyboardMode {
        get {
            lock.lock()
            defer { lock.unlock() }
            return _mode
        }
        set {
            lock.lock()
            defer { lock.unlock() }
            guard _mode != newValue else { return }
            _mode = newValue
            resetInternal()
        }
    }

    /// Clears any pending syllable or apostrophe state (e.g., on Delete, arrows, mouse click, app switch, or mode change).
    public func reset() {
        lock.lock()
        defer { lock.unlock() }
        resetInternal()
    }

    /// Processes a single character and returns the edit action to inject into the active application.
    public func processKey(_ ch: Character) -> KeyAction {
        lock.lock()
        defer { lock.unlock() }
        return processKeyInternal(ch)
    }

    /// Converts an entire ASCII input string in the current mode (used for tests and previews).
    public func convertText(_ input: String) -> String {
        lock.lock()
        defer { lock.unlock() }

        resetInternal()
        var utf16Buffer: [UInt16] = []

        for ch in input {
            let action = processKeyInternal(ch)
            if !action.handled {
                utf16Buffer.append(contentsOf: String(ch).utf16)
                continue
            }

            if action.backspaces > 0, utf16Buffer.count >= action.backspaces {
                utf16Buffer.removeLast(action.backspaces)
            }
            utf16Buffer.append(contentsOf: action.outputText.utf16)
        }

        resetInternal()
        return String(utf16CodeUnits: utf16Buffer, count: utf16Buffer.count)
    }

    private func processKeyInternal(_ ch: Character) -> KeyAction {
        if _mode == .english {
            return KeyAction(handled: false, backspaces: 0, outputText: "")
        }

        let root = _mode == .unicode ? unicodeRoot : amharicRoot

        // 1. Try extending the current phonetic sequence.
        if currentNode !== root, let nextNode = currentNode.children[ch] {
            let backspaces = lastOutputLength
            let output = nextNode.output ?? ""

            if !nextNode.children.isEmpty {
                currentNode = nextNode
                lastOutputLength = output.utf16.count
            } else {
                // Terminal leaf with no further extensions (e.g., '', ,,, ;;, ::, :-).
                resetInternal()
            }

            return KeyAction(handled: true, backspaces: backspaces, outputText: output)
        }

        // 2. Otherwise commit the previous character, reset to root, and start a fresh sequence.
        resetInternal()

        if let rootNext = root.children[ch] {
            let output = rootNext.output ?? ""

            if !rootNext.children.isEmpty {
                currentNode = rootNext
                lastOutputLength = output.utf16.count
            } else {
                resetInternal()
            }

            return KeyAction(handled: true, backspaces: 0, outputText: output)
        }

        // 3. Unmapped character passes straight through to macOS.
        return KeyAction(handled: false, backspaces: 0, outputText: "")
    }

    private func resetInternal() {
        currentNode = _mode == .unicode ? unicodeRoot : amharicRoot
        lastOutputLength = 0
    }

    private static func buildTrie(_ mappings: [(sequence: String, output: String)]) -> TrieNode {
        let root = TrieNode()
        for (sequence, output) in mappings where !sequence.isEmpty {
            var node = root
            for ch in sequence {
                if let child = node.children[ch] {
                    node = child
                } else {
                    let child = TrieNode()
                    node.children[ch] = child
                    node = child
                }
            }
            node.output = output
        }
        return root
    }
}
