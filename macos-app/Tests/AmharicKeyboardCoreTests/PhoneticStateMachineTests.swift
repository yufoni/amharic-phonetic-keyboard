import XCTest
@testable import AmharicKeyboardCore

final class PhoneticStateMachineTests: XCTestCase {
    private var config: MappingConfig!
    private var engine: PhoneticStateMachine!

    override func setUpWithError() throws {
        config = try MappingLoader.loadBundled()
        engine = PhoneticStateMachine(config: config)
    }

    func testPdfPage1Examples() {
        engine.mode = .amharic
        XCTAssertEqual(engine.convertText("selam"), "ሰላም")
        XCTAssertEqual(engine.convertText("TienaysTlN"), "ጤናይስጥልኝ")
        XCTAssertEqual(engine.convertText("sselam"), "ሠላም")
        XCTAssertEqual(engine.convertText("SSeHey"), "ፀሐይ")
        XCTAssertEqual(engine.convertText("mua"), "ሟ")
        XCTAssertEqual(engine.convertText("guie"), "ጔ")
        XCTAssertEqual(engine.convertText("gebr'iel"), "ገብርኤል")
        XCTAssertEqual(engine.convertText("mel'ak"), "መልአክ")
        XCTAssertEqual(engine.convertText("m'eeraf"), "ምዕራፍ")
    }

    func testAlefAndAynDualForms() {
        engine.mode = .amharic
        XCTAssertEqual(engine.convertText("a u i ea ie e o ae"), "አ ኡ ኢ ኣ ኤ እ ኦ ኧ")
        XCTAssertEqual(engine.convertText("A Au Ai Aa Aie Ae Ao"), "ዐ ዑ ዒ ዓ ዔ ዕ ዖ")
        XCTAssertEqual(engine.convertText("aaa uu ii aa iie ee oo"), "ዐ ዑ ዒ ዓ ዔ ዕ ዖ")
    }

    func testPunctuationAndEthiopicNumeralsInAmharicMode() {
        engine.mode = .amharic
        XCTAssertEqual(engine.convertText(": :: , ,, ,,, ; ;; :- ''"), "፡ ። ፣ ፥ , ፤ ; ፦ '")
        XCTAssertEqual(engine.convertText("::::"), "።።")
        XCTAssertEqual(engine.convertText(",,,,"), ",፣")
        XCTAssertEqual(engine.convertText(";;;"), ";፤")
        XCTAssertEqual(engine.convertText("'''1"), "'፩")
        XCTAssertEqual(
            engine.convertText("'1 '2 '3 '4 '5 '6 '7 '8 '9 '10 '20 '30 '40 '50 '60 '70 '80 '90 '100 '1000 '10000"),
            "፩ ፪ ፫ ፬ ፭ ፮ ፯ ፰ ፱ ፲ ፳ ፴ ፵ ፶ ፷ ፸ ፹ ፺ ፻ ፲፻ ፼"
        )
    }

    func testMultiCharacterBackspaceFor1000To10000() {
        engine.mode = .amharic
        engine.reset()
        _ = engine.processKey("'")
        _ = engine.processKey("1")
        _ = engine.processKey("0")
        _ = engine.processKey("0")
        let thousand = engine.processKey("0")
        XCTAssertEqual(thousand, KeyAction(handled: true, backspaces: 1, outputText: "፲፻"))

        let tenThousand = engine.processKey("0")
        XCTAssertEqual(tenThousand, KeyAction(handled: true, backspaces: 2, outputText: "፼"))
    }

    func testExhaustiveAmharicAndUnicodeMappings() {
        engine.mode = .amharic
        let amharicMappings = MappingLoader.enumerateMappings(config: config, mode: .amharic)
        XCTAssertEqual(amharicMappings.count, 319)
        for (sequence, expected) in amharicMappings {
            XCTAssertEqual(engine.convertText(sequence), expected, "Amharic mapping failed for '\(sequence)'")
        }

        engine.mode = .unicode
        let unicodeMappings = MappingLoader.enumerateMappings(config: config, mode: .unicode)
        XCTAssertEqual(unicodeMappings.count, 489)
        for (sequence, expected) in unicodeMappings {
            XCTAssertEqual(engine.convertText(sequence), expected, "Unicode mapping failed for '\(sequence)'")
        }
    }

    func testModeIsolationAndUnicodeExtensions() {
        engine.mode = .amharic
        XCTAssertEqual(engine.convertText("moa"), "ሞአ")
        XCTAssertEqual(engine.convertText("Ge"), "Gእ")
        XCTAssertEqual(engine.convertText("Qe"), "Qእ")
        XCTAssertEqual(engine.convertText("123"), "123")

        engine.mode = .unicode
        XCTAssertEqual(engine.convertText("Ge Gu Gi Ga Gie G Go Gue Gui Guu Gua Guie"), "ጘ ጙ ጚ ጛ ጜ ጝ ጞ ⶓ ⶔ ⶖ ጟ ⶕ")
        XCTAssertEqual(engine.convertText("xxe cce ZZe CCe"), "ⶠ ⶨ ⶰ ⶸ")
        XCTAssertEqual(engine.convertText("_1 _2 _3 _4 _5 _6 _7 _8 _0 ? :+ :#"), "᎐ ᎑ ᎒ ᎓ ᎔ ᎕ ᎖ ᎘ ᎙ ፧ ፠ ፨")
        XCTAssertEqual(engine.convertText("1 10 100 1000 10000"), "፩ ፲ ፻ ፲፻ ፼")
        XCTAssertEqual(engine.convertText("hoa moa De qyi Kya bui fui pui Qe Kue"), "ሇ ⶁ ዸ ⷂ ⷓ ᎅ ᎉ ᎍ ቐ ዀ")
        XCTAssertEqual(engine.convertText("foo_bar"), "ፎኦ_ባር")
    }

    func testStateResetAndEnglishPassThrough() {
        engine.mode = .amharic
        engine.reset()
        XCTAssertEqual(engine.processKey("s").outputText, "ስ")
        engine.reset()
        XCTAssertEqual(engine.processKey("a"), KeyAction(handled: true, backspaces: 0, outputText: "አ"))

        engine.mode = .english
        XCTAssertEqual(engine.convertText("selam 123 ; '"), "selam 123 ; '")
    }
}
