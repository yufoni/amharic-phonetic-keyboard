using System.Net;
using System.Text;
using AmharicKeyboard.Core.Engine;
using AmharicKeyboard.Core.Models;

namespace ManualGenerator;

internal static class Program
{
    private static int Main(string[] args)
    {
        string outputHtmlPath = args.Length > 0
            ? Path.GetFullPath(args[0])
            : Path.GetFullPath("AmharicKeyboard_User_Manual.html");

        var config = MappingLoader.LoadEmbedded();
        string html = BuildHtml(config);
        File.WriteAllText(outputHtmlPath, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        Console.WriteLine($"Generated HTML manual: {outputHtmlPath}");
        return 0;
    }

    private static string BuildHtml(MappingConfig config)
    {
        var sb = new StringBuilder();
        sb.Append("""
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <title>Amharic Phonetic Keyboard — User Manual | yefoni</title>
  <style>
    @page {
      size: A4;
      margin: 14mm 14mm 16mm 14mm;
    }
    * { box-sizing: border-box; }
    body {
      margin: 0;
      padding: 0;
      font-family: "Segoe UI", "Ebrima", "Nyala", sans-serif;
      color: #0f172a;
      font-size: 9.6pt;
      line-height: 1.45;
      background: #ffffff;
    }
    .am {
      font-family: "Ebrima", "Nyala", "Abyssinica SIL", "Segoe UI", sans-serif;
    }
    .hero {
      background: linear-gradient(135deg, #1e3a8a 0%, #1d4ed8 60%, #0f766e 100%);
      color: #ffffff;
      border-radius: 12px;
      padding: 20px 24px;
      margin-bottom: 14px;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .hero-left {
      display: flex;
      align-items: center;
      gap: 16px;
    }
    .logo-badge {
      width: 54px;
      height: 54px;
      border-radius: 12px;
      background: rgba(255,255,255,0.16);
      border: 2px solid rgba(255,255,255,0.45);
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 30pt;
      font-weight: 700;
      font-family: "Ebrima", "Nyala", sans-serif;
      flex-shrink: 0;
    }
    .hero h1 {
      margin: 0 0 2px 0;
      font-size: 18pt;
      font-weight: 700;
      letter-spacing: -0.2px;
    }
    .hero .subtitle-am {
      font-size: 12.5pt;
      opacity: 0.95;
      font-weight: 600;
      margin-bottom: 6px;
    }
    .hero-meta {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
    }
    .pill {
      display: inline-block;
      padding: 2px 9px;
      border-radius: 999px;
      font-size: 8.3pt;
      font-weight: 600;
      background: rgba(255,255,255,0.18);
      border: 1px solid rgba(255,255,255,0.3);
      color: #ffffff;
    }
    h2 {
      font-size: 12pt;
      color: #1e3a8a;
      border-bottom: 2px solid #dbeafe;
      padding-bottom: 4px;
      margin: 14px 0 8px 0;
      page-break-after: avoid;
    }
    .bilingual-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 10px;
      margin-bottom: 10px;
    }
    .card {
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      padding: 10px 12px;
      background: #f8fafc;
      break-inside: avoid;
    }
    .card-title {
      font-weight: 700;
      font-size: 9.8pt;
      color: #0f172a;
      margin-bottom: 5px;
    }
    .card ul {
      margin: 4px 0 0 0;
      padding-left: 16px;
    }
    .card li { margin-bottom: 3px; }
    .mode-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 10px;
      margin-bottom: 10px;
      break-inside: avoid;
    }
    .mode-card {
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      padding: 9px 11px;
      background: #ffffff;
    }
    .mode-head {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 5px;
    }
    .tray-dot {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 28px;
      height: 24px;
      padding: 0 5px;
      border-radius: 6px;
      color: #fff;
      font-weight: 700;
      font-size: 9.5pt;
      font-family: "Ebrima", "Nyala", sans-serif;
      flex-shrink: 0;
    }
    .dot-am { background: #1d4ed8; }
    .dot-uni { background: #0f766e; }
    .dot-en { background: #475569; }
    kbd {
      display: inline-block;
      padding: 1px 5px;
      font-family: Consolas, "Courier New", monospace;
      font-size: 8.3pt;
      font-weight: 600;
      color: #0f172a;
      background: #e2e8f0;
      border: 1px solid #94a3b8;
      border-radius: 4px;
    }
    code {
      font-family: Consolas, "Courier New", monospace;
      font-size: 8.6pt;
      background: #eef2ff;
      color: #1e3a8a;
      padding: 1px 4px;
      border-radius: 3px;
    }
    .rules-list {
      display: grid;
      grid-template-columns: 1fr;
      gap: 7px;
      margin-bottom: 10px;
    }
    .rule-box {
      border: 1px solid #e2e8f0;
      border-left: 4px solid #1d4ed8;
      border-radius: 6px;
      padding: 8px 11px;
      background: #ffffff;
      break-inside: avoid;
    }
    .rule-box.teal { border-left-color: #0f766e; }
    .rule-header {
      font-weight: 700;
      color: #0f172a;
      margin-bottom: 3px;
      display: flex;
      justify-content: space-between;
      gap: 8px;
    }
    .rule-cols {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 12px;
    }
    .example-bar {
      margin-top: 5px;
      padding: 4px 8px;
      background: #f1f5f9;
      border-radius: 4px;
      font-size: 9.2pt;
    }
    .page-break {
      page-break-before: always;
    }
    table.ref {
      width: 100%;
      border-collapse: collapse;
      font-size: 8.4pt;
      margin-bottom: 10px;
    }
    table.ref th {
      background: #1e3a8a;
      color: #ffffff;
      font-weight: 600;
      padding: 4px 5px;
      text-align: center;
      border: 1px solid #1e3a8a;
    }
    table.ref td {
      border: 1px solid #cbd5e1;
      padding: 3px 4px;
      text-align: center;
      vertical-align: middle;
    }
    table.ref tr:nth-child(even) td {
      background: #f8fafc;
    }
    table.ref td.fam {
      font-weight: 700;
      background: #eff6ff;
      color: #1e3a8a;
      white-space: nowrap;
    }
    .g-char {
      font-family: "Ebrima", "Nyala", "Abyssinica SIL", sans-serif;
      font-size: 11pt;
      font-weight: 600;
      color: #0f172a;
      display: block;
      line-height: 1.15;
    }
    .g-key {
      font-family: Consolas, "Courier New", monospace;
      font-size: 7.5pt;
      color: #475569;
      display: block;
      line-height: 1.1;
    }
    .labio-cell {
      text-align: left !important;
      padding: 3px 6px !important;
    }
    .labio-chip {
      display: inline-block;
      margin: 1px 4px 1px 0;
      white-space: nowrap;
    }
    .labio-chip .c {
      font-family: "Ebrima", "Nyala", sans-serif;
      font-size: 10pt;
      font-weight: 600;
    }
    .labio-chip .k {
      font-family: Consolas, monospace;
      font-size: 7.5pt;
      color: #475569;
    }
    .two-col-tables {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 12px;
      break-inside: avoid;
    }
    .ext-group {
      margin-bottom: 9px;
      break-inside: avoid;
    }
    .ext-title {
      font-weight: 700;
      font-size: 9.2pt;
      color: #0f766e;
      background: #f0fdfa;
      border: 1px solid #99f6e4;
      border-radius: 5px 5px 0 0;
      padding: 4px 8px;
    }
    .ext-grid {
      display: flex;
      flex-wrap: wrap;
      gap: 4px;
      border: 1px solid #cbd5e1;
      border-top: none;
      border-radius: 0 0 5px 5px;
      padding: 6px;
      background: #ffffff;
    }
    .ext-item {
      border: 1px solid #e2e8f0;
      border-radius: 4px;
      padding: 2px 6px;
      text-align: center;
      min-width: 44px;
      background: #f8fafc;
    }
    .footer-note {
      margin-top: 10px;
      padding-top: 6px;
      border-top: 1px solid #e2e8f0;
      font-size: 8.2pt;
      color: #64748b;
      display: flex;
      justify-content: space-between;
    }
  </style>
</head>
<body>
""");

        // Cover / Hero Header
        sb.Append("""
  <div class="hero">
    <div class="hero-left">
      <div class="logo-badge">አ</div>
      <div>
        <h1>Amharic Phonetic Keyboard — User Manual</h1>
        <div class="subtitle-am am">የአማርኛ ፎነቲክ ኪቦርድ — የአጠቃቀም መመሪያ</div>
        <div class="hero-meta">
          <span class="pill">Published by yefoni</span>
          <span class="pill">Version 1.0.0</span>
          <span class="pill">Windows 10 / 11 &amp; macOS (Universal)</span>
        </div>
      </div>
    </div>
  </div>
""");

        // Section 1: Installation & Launch
        sb.Append("""
  <h2>1. Installation &amp; Launching &nbsp;|&nbsp; <span class="am">መጫን እና መጀመር</span></h2>
  <div class="bilingual-grid">
    <div class="card">
      <div class="card-title">English — Windows &amp; macOS Setup</div>
      <ul>
        <li><strong>Windows:</strong> Run <code>AmharicKeyboard_Setup.exe</code> (or launch <code>AmharicKeyboard.exe</code>). Closing the window minimizes the app to the taskbar <strong>System Tray</strong> so it works in any app.</li>
        <li><strong>macOS:</strong> Open <code>AmharicKeyboard_macOS_yefoni.dmg</code>, drag <code>AmharicKeyboard.app</code> to <strong>Applications</strong>, and launch it from the <strong>Menu Bar</strong>.</li>
        <li><strong>macOS Accessibility Permission:</strong> On first launch on Mac, click <em>Grant Access…</em> (or go to <em>System Settings &rarr; Privacy &amp; Security &rarr; Accessibility</em>) and enable <strong>Amharic Phonetic Keyboard</strong> so typing works across all macOS apps.</li>
      </ul>
    </div>
    <div class="card am">
      <div class="card-title">አማርኛ — አጫጫን እና አጀማመር (Windows እና macOS)</div>
      <ul>
        <li><strong>Windows፦</strong> <code>AmharicKeyboard_Setup.exe</code>ን በመክፈት ይጫኑ። መስኮቱን ሲዘጉ ፕሮግራሙ ከታስክባር አጠገብ (<strong>System Tray</strong>) ሆኖ መሥራቱን ይቀጥላል።</li>
        <li><strong>macOS፦</strong> <code>AmharicKeyboard_macOS_yefoni.dmg</code>ን ይክፈቱና <code>AmharicKeyboard.app</code>ን ወደ <strong>Applications</strong> ይውሰዱት፤ ከዚያ ከላይኛው <strong>Menu Bar</strong> ይጀምሩት።</li>
        <li><strong>የmacOS ፈቃድ (Accessibility)፦</strong> ለመጀመሪያ ጊዜ ሲከፍቱ <em>Grant Access…</em>ን ይጫኑ ወይም <em>System Settings &rarr; Privacy &amp; Security &rarr; Accessibility</em> ውስጥ ፕሮግራሙን ያብሩት።</li>
      </ul>
    </div>
  </div>
""");

        // Section 2: Mode Switching & Tray / Menu Bar
        sb.Append("""
  <h2>2. Mode Switching &amp; Shortcuts &nbsp;|&nbsp; <span class="am">ሁነታ መቀያየሪያ እና አቋራጭ ቁልፎች</span></h2>
  <div class="mode-grid">
    <div class="mode-card">
      <div class="mode-head">
        <span class="tray-dot dot-am">አ</span>
        <div>
          <strong>Amharic Keyboard</strong><br/>
          <span style="font-size:8.2pt;">Win: <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>A</kbd> &nbsp;|&nbsp; Mac: <kbd>Ctrl</kbd>+<kbd>Opt</kbd>+<kbd>A</kbd></span>
        </div>
      </div>
      <div>Types standard Amharic letters, punctuation, and <code>'</code>-prefixed Ethiopic numerals (Pages 1–3). Disallows non-Amharic extensions to prevent typos.</div>
      <div class="am" style="margin-top:4px; color:#334155;">መደበኛ የአማርኛ ፊደላትን፣ ሥርዓተ ነጥቦችን እና በ<code>'</code> የሚጀምሩ ቁጥሮችን ይጽፋል።</div>
    </div>
    <div class="mode-card">
      <div class="mode-head">
        <span class="tray-dot dot-uni">ሀ+</span>
        <div>
          <strong>Unicode (All Languages)</strong><br/>
          <span style="font-size:8.2pt;">Win: <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Y</kbd> &nbsp;|&nbsp; Mac: <kbd>Ctrl</kbd>+<kbd>Opt</kbd>+<kbd>Y</kbd></span>
        </div>
      </div>
      <div>Unlocks all 460+ Ethiopic letters (Awngi, Blin, Bench, Ge'ez cantillation, Me'en, Oromo/Sidama, Sebatbeit, Tigrinya) and direct numbers <code>1</code>–<code>10000</code>.</div>
      <div class="am" style="margin-top:4px; color:#334155;">ለሌሎች የኢትዮጵያ ቋንቋዎች፣ ለግዕዝ ምልክቶች እና ያለ <code>'</code> ቁጥር ለመጻፍ ያገለግላል።</div>
    </div>
    <div class="mode-card">
      <div class="mode-head">
        <span class="tray-dot dot-en">EN</span>
        <div>
          <strong>Off (English)</strong><br/>
          <span style="font-size:8.2pt; color:#475569;">System Tray (Win) / Menu Bar (Mac) or repeat hotkey</span>
        </div>
      </div>
      <div>Returns to normal English typing. Click the Windows System Tray or macOS Menu Bar icon anytime to switch modes, open the Typing Guide &amp; Test Pad, or Quit.</div>
      <div class="am" style="margin-top:4px; color:#334155;">ወደ መደበኛ እንግሊዝኛ አጻጻፍ ይመልሳል። በSystem Tray ወይም በMenu Bar አዶ መመሪያውን መክፈት ይቻላል።</div>
    </div>
  </div>
""");

        // Section 3: Core Phonetic Typing Rules
        sb.Append("""
  <h2>3. Phonetic Typing Rules &nbsp;|&nbsp; <span class="am">የፎነቲክ አጻጻፍ ሕጎች</span></h2>
  <div class="rules-list">
    <div class="rule-box">
      <div class="rule-header">
        <span>A. Basic Phonetic Matching &amp; Vowels</span>
        <span class="am">ሀ. መሠረታዊ የድምፅ እና አናባቢ አጻጻፍ</span>
      </div>
      <div class="rule-cols">
        <div>Consonants start in the 6th (ሳድስ) form and combine with vowels: <code>e</code> (1st), <code>u</code> (2nd), <code>i</code> (3rd), <code>a</code> (4th), <code>ie</code> (5th), <code>o</code> (7th).</div>
        <div class="am">ተነባቢ ፊደላት መጀመሪያ በሳድስ (6ኛ) ይጻፉና አናባቢ ሲከተላቸው (<code>e, u, i, a, ie, o</code>) ወደ ሌሎች ቅርጾች ይቀየራሉ።</div>
      </div>
      <div class="example-bar am"><strong>Example / ምሳሌ፦</strong> <code>selam</code> &rarr; <strong>ሰላም</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>be bu bi ba bie b bo</code> &rarr; <strong>በ ቡ ቢ ባ ቤ ብ ቦ</strong></div>
    </div>

    <div class="rule-box">
      <div class="rule-header">
        <span>B. Capital Letters &amp; Double Keys</span>
        <span class="am">ለ. ትልቅ (Capital) ፊደላት እና ድርብ ቁልፎች</span>
      </div>
      <div class="rule-cols">
        <div>When the sound you want is not on the lowercase key, try <strong>Capital</strong> first (<code>T</code>&rarr;ጥ, <code>N</code>&rarr;ኝ, <code>H</code>&rarr;ሕ, <code>C</code>&rarr;ጭ, <code>S</code>&rarr;ጽ). If needed, press the key <strong>twice</strong> (<code>ss</code>&rarr;ሥ, <code>SS</code>&rarr;ፅ, <code>hh</code>&rarr;ኅ).</div>
        <div class="am">የሚፈልጉት ድምፅ በትንሹ ቁልፍ ካልመጣ በ<strong>Capital</strong> ይሞክሩ (<code>T</code>&rarr;ጥ፣ <code>N</code>&rarr;ኝ)። ካልሆነ ቁልፉን <strong>ሁለት ጊዜ</strong> ይጫኑ (<code>ss</code>&rarr;ሥ፣ <code>SS</code>&rarr;ፅ፣ <code>hh</code>&rarr;ኅ)።</div>
      </div>
      <div class="example-bar am"><strong>Example / ምሳሌ፦</strong> <code>TienaysTlN</code> &rarr; <strong>ጤናይስጥልኝ</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>sselam</code> &rarr; <strong>ሠላም</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>SSeHey</code> &rarr; <strong>ፀሐይ</strong></div>
    </div>

    <div class="rule-box">
      <div class="rule-header">
        <span>C. Extra Letters (Labiovelars after <code>u</code>)</span>
        <span class="am">ሐ. ተጨማሪ ዘመደ-ፊደላት (ከ <code>u</code> በኋላ)</span>
      </div>
      <div class="rule-cols">
        <div>Type an extra vowel directly after <code>u</code> (<code>ua</code>, <code>ue</code>, <code>ui</code>, <code>uu</code>, <code>uie</code>) to form ዘመደ- letters such as ሏ, ሟ, ጔ, ቋ.</div>
        <div class="am">ከ<code>u</code> በኋላ ሌላ አናባቢ (<code>ua</code>, <code>ue</code>, <code>ui</code>, <code>uu</code>, <code>uie</code>) በመጨመር እንደ ሏ፣ ሟ፣ ጔ፣ ቋ ያሉ ፊደላትን መጻፍ ይቻላል።</div>
      </div>
      <div class="example-bar am"><strong>Example / ምሳሌ፦</strong> <code>mua</code> &rarr; <strong>ሟ</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>guie</code> &rarr; <strong>ጔ</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>qua</code> &rarr; <strong>ቋ</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>kue</code> &rarr; <strong>ኰ</strong></div>
    </div>

    <div class="rule-box">
      <div class="rule-header">
        <span>D. Apostrophe (<code>'</code>) Syllable Separator &amp; Escapes</span>
        <span class="am">መ. አፖስትሮፊ (<code>'</code>) መለያ እና ምልክቶች</span>
      </div>
      <div class="rule-cols">
        <div>Use <code>'</code> to separate a 6th-order letter from a following vowel so they do not merge (e.g. ርኤ instead of ሬ). Type <code>''</code> twice for a literal apostrophe, <code>,,,</code> for English comma, and <code>;;</code> for English semicolon.</div>
        <div class="am">ሳድስ ፊደል ከሚቀጥለው አናባቢ ጋር እንዳይዋሐድ በመካከላቸው <code>'</code> ያስገቡ (ለምሳሌ <code>gebr'iel</code> &rarr; ገብርኤል)። <code>''</code>ን ሁለት ጊዜ መጫን <code>'</code> ይሰጣል።</div>
      </div>
      <div class="example-bar am"><strong>Example / ምሳሌ፦</strong> <code>mel'ak</code> &rarr; <strong>መልአክ</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>m'eeraf</code> &rarr; <strong>ምዕራፍ</strong> &nbsp;&nbsp;|&nbsp;&nbsp; <code>gebr'iel</code> &rarr; <strong>ገብርኤል</strong></div>
    </div>

    <div class="rule-box teal">
      <div class="rule-header">
        <span>E. Ethiopic Numerals &amp; Punctuation (Amharic vs. Unicode Mode)</span>
        <span class="am">ሠ. የግዕዝ ቁጥሮች እና ሥርዓተ ነጥብ</span>
      </div>
      <div class="rule-cols">
        <div>In <strong>Amharic mode</strong>, prefix numbers with <code>'</code> (<code>'1</code>&rarr;፩, <code>'10</code>&rarr;፲, <code>'100</code>&rarr;፻, <code>'1000</code>&rarr;፲፻, <code>'10000</code>&rarr;፼); plain digits stay <code>123</code>. In <strong>Unicode mode</strong>, typing <code>1</code>–<code>10000</code> directly emits ፩–፼.</div>
        <div class="am">በ<strong>አማርኛ ሁነታ</strong> የግዕዝ ቁጥር ለመጻፍ ከፊት <code>'</code> ያስገቡ (<code>'1</code>&rarr;፩)፤ በ<strong>ዩኒኮድ ሁነታ</strong> ግን ያለ <code>'</code> በቀጥታ <code>1</code>&rarr;፩ ይጽፋል።</div>
      </div>
      <div class="example-bar am"><strong>Example / ምሳሌ፦</strong> <code>:</code> &rarr; <strong>፡</strong> &nbsp;|&nbsp; <code>::</code> &rarr; <strong>።</strong> &nbsp;|&nbsp; <code>:-</code> &rarr; <strong>፦</strong> &nbsp;|&nbsp; <code>,</code> &rarr; <strong>፣</strong> &nbsp;|&nbsp; <code>,,</code> &rarr; <strong>፥</strong> &nbsp;|&nbsp; <code>;</code> &rarr; <strong>፤</strong> &nbsp;|&nbsp; <code>'1</code> &rarr; <strong>፩</strong></div>
    </div>
  </div>
""");

        // Page 2: Full Amharic Typing Table
        sb.Append("""
  <div class="page-break"></div>
  <h2>4. Amharic Typing Table (34 Families) &nbsp;|&nbsp; <span class="am">ሙሉ የአማርኛ ፊደላት ሠንጠረዥ</span></h2>
  <table class="ref">
    <thead>
      <tr>
        <th>ቤተሰብ</th>
        <th>ግዕዝ (1)</th>
        <th>ካዕብ (2)</th>
        <th>ሣልስ (3)</th>
        <th>ራብዕ (4)</th>
        <th>ኃምስ (5)</th>
        <th>ሳድስ (6)</th>
        <th>ሳብዕ (7)</th>
        <th>ዘመደ-* (Labiovelars)</th>
      </tr>
    </thead>
    <tbody>
""");

        foreach (var fam in config.Amharic.Families)
        {
            sb.Append("      <tr>");
            sb.Append($"<td class=\"fam am\">{Esc(fam.Name)}</td>");
            for (int order = 1; order <= 7; order++)
            {
                var entry = fam.Entries.FirstOrDefault(e => e.Order == order);
                if (entry is null)
                {
                    sb.Append("<td></td>");
                }
                else
                {
                    sb.Append($"<td><span class=\"g-char\">{Esc(entry.Char)}</span><span class=\"g-key\">{Esc(entry.KeysDisplay)}</span></td>");
                }
            }

            var extras = fam.Entries.Where(e => e.Order is >= 8).ToList();
            if (extras.Count == 0)
            {
                sb.Append("<td></td>");
            }
            else
            {
                sb.Append("<td class=\"labio-cell\">");
                foreach (var ex in extras)
                {
                    sb.Append($"<span class=\"labio-chip\"><span class=\"c\">{Esc(ex.Char)}</span> <span class=\"k\">{Esc(ex.KeysDisplay)}</span></span>");
                }
                sb.Append("</td>");
            }
            sb.AppendLine("</tr>");
        }

        sb.Append("""
    </tbody>
  </table>
""");

        // Page 3: Punctuation, Numbers & Start of Unicode Extensions
        sb.Append("""
  <div class="page-break"></div>
  <h2>5. Punctuation &amp; Ethiopic Numerals &nbsp;|&nbsp; <span class="am">ሥርዓተ ነጥብ እና የግዕዝ ቁጥሮች</span></h2>
  <div class="two-col-tables">
    <table class="ref">
      <thead>
        <tr>
          <th>Symbol</th>
          <th>Keys</th>
          <th>Description / መግለጫ</th>
        </tr>
      </thead>
      <tbody>
""");

        foreach (var p in config.Amharic.Punctuation)
        {
            sb.AppendLine($"        <tr><td><span class=\"g-char\">{Esc(p.Char)}</span></td><td><code>{Esc(p.KeysDisplay)}</code></td><td style=\"text-align:left;\">{Esc(p.Description ?? "")}</td></tr>");
        }
        sb.AppendLine("        <tr><td><span class=\"g-char\">፧</span></td><td><code>?</code></td><td style=\"text-align:left;\">Ge'ez question mark (Unicode mode)</td></tr>");
        sb.AppendLine("        <tr><td><span class=\"g-char\">፠</span></td><td><code>:+</code></td><td style=\"text-align:left;\">Ge'ez section mark (Unicode mode)</td></tr>");
        sb.AppendLine("        <tr><td><span class=\"g-char\">፨</span></td><td><code>:#</code></td><td style=\"text-align:left;\">Ge'ez paragraph separator (Unicode mode)</td></tr>");

        sb.Append("""
      </tbody>
    </table>

    <table class="ref">
      <thead>
        <tr>
          <th>Numeral</th>
          <th>Amharic Mode</th>
          <th>Unicode Mode</th>
        </tr>
      </thead>
      <tbody>
""");

        foreach (var n in config.Amharic.Numbers)
        {
            string amKey = n.KeysDisplay;
            string uniKey = amKey.StartsWith("'", StringComparison.Ordinal) ? amharicKeySubstring(amKey) : amKey;
            sb.AppendLine($"        <tr><td><span class=\"g-char\">{Esc(n.Char)}</span></td><td><code>{Esc(amKey)}</code></td><td><code>{Esc(uniKey)}</code></td></tr>");
        }

        static string amharicKeySubstring(string key) => key.Substring(1);

        sb.Append("""
      </tbody>
    </table>
  </div>

  <h2>6. Unicode Keyboard (All Languages: Win <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>Y</kbd> | Mac <kbd>Ctrl</kbd>+<kbd>Opt</kbd>+<kbd>Y</kbd>) &nbsp;|&nbsp; <span class="am">ሁሉም ቋንቋዎች</span></h2>
""");

        foreach (var group in config.UnicodeExtensions.Groups)
        {
            if (group.Name.IndexOf("Direct Numbers", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            sb.AppendLine("  <div class=\"ext-group\">");
            sb.AppendLine($"    <div class=\"ext-title\">{Esc(group.Name)}</div>");
            sb.AppendLine("    <div class=\"ext-grid\">");
            foreach (var entry in group.Entries)
            {
                if (entry.Keys.Count == 1 && entry.Keys[0] == "_")
                    continue;

                sb.AppendLine($"      <div class=\"ext-item\"><span class=\"g-char\">{Esc(entry.Char)}</span><span class=\"g-key\">{Esc(entry.KeysDisplay)}</span></div>");
            }
            sb.AppendLine("    </div>");
            sb.AppendLine("  </div>");
        }

        sb.Append("""
  <div class="footer-note">
    <span>Amharic Phonetic Keyboard v1.0.0 — Developed &amp; Published by <strong>yefoni</strong></span>
    <span class="am">በ <strong>yefoni</strong> የተዘጋጀ የአማርኛ ፎነቲክ ኪቦርድ መመሪያ</span>
  </div>
</body>
</html>
""");

        return sb.ToString();
    }

    private static string Esc(string text) => WebUtility.HtmlEncode(text);
}
