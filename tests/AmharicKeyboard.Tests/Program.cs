using AmharicKeyboard.Core.Engine;
using AmharicKeyboard.Core.Models;

namespace AmharicKeyboard.Tests;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static int Main()
    {
        var config = MappingLoader.LoadEmbedded();
        var engine = new PhoneticStateMachine(config);

        Console.WriteLine("Running Amharic Phonetic Keyboard automated tests...");

        // 1. PDF Page 1 examples (Amharic mode)
        engine.Mode = KeyboardMode.Amharic;
        AssertConvert(engine, "selam", "ሰላም", "PDF example: selam");
        AssertConvert(engine, "TienaysTlN", "ጤናይስጥልኝ", "PDF example: TienaysTlN");
        AssertConvert(engine, "sselam", "ሠላም", "PDF example: sselam");
        AssertConvert(engine, "SSeHey", "ፀሐይ", "PDF example: SSeHey");
        AssertConvert(engine, "mua", "ሟ", "PDF example: mua");
        AssertConvert(engine, "guie", "ጔ", "PDF example: guie");
        AssertConvert(engine, "gebr'iel", "ገብርኤል", "PDF example: gebr'iel");
        AssertConvert(engine, "mel'ak", "መልአክ", "PDF example: mel'ak");
        AssertConvert(engine, "m'eeraf", "ምዕራፍ", "PDF example: m'eeraf");

        // 2. ዐይን dual forms and አልፍ vowels
        AssertConvert(engine, "a u i ea ie e o ae", "አ ኡ ኢ ኣ ኤ እ ኦ ኧ", "Alef vowels");
        AssertConvert(engine, "A Au Ai Aa Aie Ae Ao", "ዐ ዑ ዒ ዓ ዔ ዕ ዖ", "Ayn uppercase forms");
        AssertConvert(engine, "aaa uu ii aa iie ee oo", "ዐ ዑ ዒ ዓ ዔ ዕ ዖ", "Ayn lowercase repeated forms");

        // 3. Punctuation & numbers in Amharic mode
        AssertConvert(engine, ": :: , ,, ,,, ; ;; :- ''", "፡ ። ፣ ፥ , ፤ ; ፦ '", "Amharic punctuation & English toggles");
        AssertConvert(engine, "::::", "።።", "Double full stop");
        AssertConvert(engine, ",,,,", ",፣", "Comma cycle wrap");
        AssertConvert(engine, ";;;", ";፤", "Semicolon cycle wrap");
        AssertConvert(engine, "'''1", "'፩", "Literal apostrophe followed by Ethiopic number");
        AssertConvert(engine, "'1 '2 '3 '4 '5 '6 '7 '8 '9 '10 '20 '30 '40 '50 '60 '70 '80 '90 '100 '1000 '10000",
            "፩ ፪ ፫ ፬ ፭ ፮ ፯ ፰ ፱ ፲ ፳ ፴ ፵ ፶ ፷ ፸ ፹ ፺ ፻ ፲፻ ፼",
            "Amharic Ethiopic numerals");

        // 4. Verify 2-char backspace when transitioning '1000 (፲፻) -> '10000 (፼)
        engine.Reset();
        _ = engine.ProcessKey('\'');
        _ = engine.ProcessKey('1');
        _ = engine.ProcessKey('0');
        _ = engine.ProcessKey('0');
        var thousand = engine.ProcessKey('0');
        AssertTrue(thousand.Handled && thousand.Backspaces == 1 && thousand.OutputText == "፲፻", "'1000 output check");
        var tenThousand = engine.ProcessKey('0');
        AssertTrue(tenThousand.Handled && tenThousand.Backspaces == 2 && tenThousand.OutputText == "፼", "'10000 sends 2 backspaces for ፲፻");

        // 5. Exhaustive Amharic table check
        int amharicCount = 0;
        foreach (var (seq, expected) in MappingLoader.EnumerateMappings(config, KeyboardMode.Amharic))
        {
            AssertConvert(engine, seq, expected, $"Amharic mapping '{seq}'");
            amharicCount++;
        }

        // 6. Mode isolation: non-Amharic sequences should NOT produce Unicode-only glyphs in Amharic mode
        AssertConvert(engine, "moa", "ሞአ", "Amharic mode blocks Me'en moa");
        AssertConvert(engine, "Ge", "Gእ", "Amharic mode blocks Awngi Ge");
        AssertConvert(engine, "Qe", "Qእ", "Amharic mode blocks Tigrinya Qe");
        AssertConvert(engine, "123", "123", "Amharic mode keeps ASCII digits without apostrophe");

        // 7. Unicode mode (Pages 4-6)
        engine.Mode = KeyboardMode.Unicode;
        int unicodeCount = 0;
        foreach (var (seq, expected) in MappingLoader.EnumerateMappings(config, KeyboardMode.Unicode))
        {
            AssertConvert(engine, seq, expected, $"Unicode mapping '{seq}'");
            unicodeCount++;
        }

        AssertConvert(engine, "Ge Gu Gi Ga Gie G Go Gue Gui Guu Gua Guie", "ጘ ጙ ጚ ጛ ጜ ጝ ጞ ⶓ ⶔ ⶖ ጟ ⶕ", "Awngi/Blin set");
        AssertConvert(engine, "xxe cce ZZe CCe", "ⶠ ⶨ ⶰ ⶸ", "Bench set");
        AssertConvert(engine, "_1 _2 _3 _4 _5 _6 _7 _8 _0 ? :+ :#", "᎐ ᎑ ᎒ ᎓ ᎔ ᎕ ᎖ ᎘ ᎙ ፧ ፠ ፨", "Ge'ez cantillation & punctuation");
        AssertConvert(engine, "1 10 100 1000 10000", "፩ ፲ ፻ ፲፻ ፼", "Unicode direct numerals");
        AssertConvert(engine, "hoa moa De qyi Kya bui fui pui Qe Kue", "ሇ ⶁ ዸ ⷂ ⷓ ᎅ ᎉ ᎍ ቐ ዀ", "Unicode extended languages");
        AssertConvert(engine, "foo_bar", "ፎኦ_ባር", "Underscore preserved in Unicode mode when not followed by digit");

        // 8. State reset mid-word
        engine.Mode = KeyboardMode.Amharic;
        engine.Reset();
        var s = engine.ProcessKey('s');
        AssertTrue(s.OutputText == "ስ", "Initial s");
        engine.Reset();
        var a = engine.ProcessKey('a');
        AssertTrue(a.Handled && a.Backspaces == 0 && a.OutputText == "አ", "After Reset(), 'a' does not modify 'ስ'");

        // 9. English pass-through mode
        engine.Mode = KeyboardMode.English;
        AssertConvert(engine, "selam 123 ; '", "selam 123 ; '", "English pass-through");

        Console.WriteLine();
        Console.WriteLine($"Checked {amharicCount} Amharic mappings and {unicodeCount} Unicode mappings.");
        Console.WriteLine($"Results: {_passed} passed, {_failed} failed.");

        return _failed == 0 ? 0 : 1;
    }

    private static void AssertConvert(PhoneticStateMachine engine, string input, string expected, string label)
    {
        string actual = engine.ConvertText(input);
        if (actual == expected)
        {
            _passed++;
        }
        else
        {
            _failed++;
            Console.Error.WriteLine($"FAIL [{label}]: input=\"{input}\" expected=\"{expected}\" actual=\"{actual}\"");
        }
    }

    private static void AssertTrue(bool condition, string label)
    {
        if (condition)
        {
            _passed++;
        }
        else
        {
            _failed++;
            Console.Error.WriteLine($"FAIL [{label}]");
        }
    }
}
