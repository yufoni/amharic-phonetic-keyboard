using AmharicKeyboard.Core.Models;

namespace AmharicKeyboard.Core.Engine;

/// <summary>
/// Result of processing a single printable character through the phonetic state machine.
/// </summary>
public readonly struct KeyAction
{
    public KeyAction(bool handled, int backspaces, string outputText)
    {
        Handled = handled;
        Backspaces = backspaces;
        OutputText = outputText;
    }

    /// <summary>True if the keystroke should be suppressed and replaced by OutputText.</summary>
    public bool Handled { get; }

    /// <summary>Number of UTF-16 code units (backspaces) to delete before injecting OutputText.</summary>
    public int Backspaces { get; }

    /// <summary>Unicode Ethiopic/punctuation text to inject.</summary>
    public string OutputText { get; }
}

/// <summary>
/// Trie-based deterministic state machine implementing Keyman-style live phonetic replacement.
/// </summary>
public sealed class PhoneticStateMachine
{
    private sealed class TrieNode
    {
        public Dictionary<char, TrieNode> Children { get; } = [];
        public string? Output { get; set; }
    }

    private readonly TrieNode _amharicRoot;
    private readonly TrieNode _unicodeRoot;
    private readonly object _sync = new();

    private KeyboardMode _mode = KeyboardMode.Amharic;
    private TrieNode _currentNode;
    private int _lastOutputLength;

    public PhoneticStateMachine(MappingConfig config)
    {
        _amharicRoot = BuildTrie(MappingLoader.EnumerateMappings(config, KeyboardMode.Amharic));
        _unicodeRoot = BuildTrie(MappingLoader.EnumerateMappings(config, KeyboardMode.Unicode));
        _currentNode = _amharicRoot;
    }

    public KeyboardMode Mode
    {
        get { lock (_sync) return _mode; }
        set
        {
            lock (_sync)
            {
                if (_mode == value) return;
                _mode = value;
                ResetInternal();
            }
        }
    }

    /// <summary>
    /// Clears any pending syllable or apostrophe state (e.g., on Backspace, arrows, focus switch, or mode change).
    /// </summary>
    public void Reset()
    {
        lock (_sync)
        {
            ResetInternal();
        }
    }

    /// <summary>
    /// Processes a single character and returns the edit action to apply to the active target application.
    /// </summary>
    public KeyAction ProcessKey(char ch)
    {
        lock (_sync)
        {
            if (_mode == KeyboardMode.English)
                return new KeyAction(false, 0, string.Empty);

            var root = _mode == KeyboardMode.Unicode ? _unicodeRoot : _amharicRoot;

            // 1. Try extending the current phonetic sequence.
            if (!ReferenceEquals(_currentNode, root) &&
                _currentNode.Children.TryGetValue(ch, out var nextNode))
            {
                int backspaces = _lastOutputLength;
                string output = nextNode.Output ?? string.Empty;

                if (nextNode.Children.Count > 0)
                {
                    _currentNode = nextNode;
                    _lastOutputLength = output.Length;
                }
                else
                {
                    // Terminal leaf with no further extensions (e.g., '', ,,, ;;, ::, :-).
                    ResetInternal();
                }

                return new KeyAction(true, backspaces, output);
            }

            // 2. Otherwise commit the previous character, reset to root, and start a fresh sequence.
            ResetInternal();

            if (root.Children.TryGetValue(ch, out var rootNext))
            {
                string output = rootNext.Output ?? string.Empty;

                if (rootNext.Children.Count > 0)
                {
                    _currentNode = rootNext;
                    _lastOutputLength = output.Length;
                }
                else
                {
                    ResetInternal();
                }

                return new KeyAction(true, 0, output);
            }

            // 3. Unmapped character passes straight through to the OS.
            return new KeyAction(false, 0, string.Empty);
        }
    }

    /// <summary>
    /// Convenience helper for testing and previewing an entire ASCII string in the given mode.
    /// </summary>
    public string ConvertText(string input)
    {
        lock (_sync)
        {
            ResetInternal();
            var buffer = new System.Text.StringBuilder();

            foreach (char ch in input)
            {
                var action = ProcessKey(ch);
                if (!action.Handled)
                {
                    buffer.Append(ch);
                    continue;
                }

                if (action.Backspaces > 0 && buffer.Length >= action.Backspaces)
                    buffer.Length -= action.Backspaces;

                buffer.Append(action.OutputText);
            }

            ResetInternal();
            return buffer.ToString();
        }
    }

    private void ResetInternal()
    {
        _currentNode = _mode == KeyboardMode.Unicode ? _unicodeRoot : _amharicRoot;
        _lastOutputLength = 0;
    }

    private static TrieNode BuildTrie(IEnumerable<(string Sequence, string Output)> mappings)
    {
        var root = new TrieNode();
        foreach (var (sequence, output) in mappings)
        {
            if (string.IsNullOrEmpty(sequence))
                continue;

            var node = root;
            foreach (char ch in sequence)
            {
                if (!node.Children.TryGetValue(ch, out var child))
                {
                    child = new TrieNode();
                    node.Children[ch] = child;
                }
                node = child;
            }

            node.Output = output;
        }
        return root;
    }
}
