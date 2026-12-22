namespace AmharicKeyboard.Core.Models;

/// <summary>
/// Active keyboard translation mode.
/// </summary>
public enum KeyboardMode
{
    /// <summary>Pass-through normal English / OS keyboard input.</summary>
    English = 0,

    /// <summary>Strict Amharic-only phonetic mapping (PDF Pages 1-3).</summary>
    Amharic = 1,

    /// <summary>Extended Ethiopic Unicode mapping for all languages (PDF Pages 4-6).</summary>
    Unicode = 2
}
