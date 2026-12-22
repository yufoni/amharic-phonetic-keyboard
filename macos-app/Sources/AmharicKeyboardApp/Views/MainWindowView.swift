import SwiftUI
import AmharicKeyboardCore

/// Observable bridge connecting AppDelegate state to SwiftUI views.
public final class AppViewModel: ObservableObject {
    @Published public var currentMode: KeyboardMode = .amharic
    @Published public var isAccessibilityGranted: Bool = false
    @Published public var isTapActive: Bool = false
    @Published public var hotkeyWarning: String?
    @Published public var scratchpadText: String = ""
    @Published public var searchText: String = ""

    public let config: MappingConfig
    public var onSelectMode: ((KeyboardMode) -> Void)?
    public var onRequestAccessibility: (() -> Void)?
    public var onRefreshAccessibility: (() -> Void)?
    public var onOpenManual: (() -> Void)?

    public init(config: MappingConfig) {
        self.config = config
    }
}

public struct MainWindowView: View {
    @ObservedObject var viewModel: AppViewModel
    @State private var selectedTab: GuideTab = .rules

    enum GuideTab: String, CaseIterable, Identifiable {
        case rules = "Rules & Examples"
        case amharic = "Amharic Letters"
        case punctuation = "Punctuation & Numbers"
        case unicode = "All Languages / Unicode"

        var id: String { rawValue }
    }

    public init(viewModel: AppViewModel) {
        self.viewModel = viewModel
    }

    public var body: some View {
        VStack(spacing: 12) {
            if !viewModel.isAccessibilityGranted {
                accessibilityBanner
            }

            headerCard
            scratchpadCard
            guideCard
        }
        .padding(16)
        .frame(minWidth: 840, minHeight: 620)
        .background(Color(nsColor: .windowBackgroundColor))
    }

    private var accessibilityBanner: some View {
        HStack(spacing: 12) {
            Image(systemName: "hand.raised.circle.fill")
                .font(.system(size: 24))
                .foregroundColor(.orange)

            VStack(alignment: .leading, spacing: 2) {
                Text("Accessibility Permission Required for System-Wide Typing")
                    .font(.headline)
                Text("Enable Amharic Phonetic Keyboard in System Settings → Privacy & Security → Accessibility so phonetic typing works in Notes, Safari, Mail, and all apps.")
                    .font(.caption)
                    .foregroundColor(.secondary)
            }

            Spacer()

            Button("Refresh") {
                viewModel.onRefreshAccessibility?()
            }

            Button("Grant Access…") {
                viewModel.onRequestAccessibility?()
            }
            .buttonStyle(.borderedProminent)
        }
        .padding(12)
        .background(Color.orange.opacity(0.12))
        .overlay(
            RoundedRectangle(cornerRadius: 10)
                .stroke(Color.orange.opacity(0.45), lineWidth: 1)
        )
        .cornerRadius(10)
    }

    private var headerCard: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack {
                ZStack {
                    RoundedRectangle(cornerRadius: 8)
                        .fill(Color(red: 0.11, green: 0.31, blue: 0.85))
                        .frame(width: 38, height: 38)
                    Text("አ")
                        .font(.system(size: 20, weight: .bold))
                        .foregroundColor(.white)
                }

                VStack(alignment: .leading, spacing: 2) {
                    HStack(spacing: 8) {
                        Text("Amharic Phonetic Keyboard")
                            .font(.title3.weight(.semibold))
                        Text("by yefoni")
                            .font(.caption.weight(.medium))
                            .padding(.horizontal, 8)
                            .padding(.vertical, 2)
                            .background(Color.secondary.opacity(0.14))
                            .cornerRadius(10)
                    }
                    Text(statusLine)
                        .font(.caption)
                        .foregroundColor(.secondary)
                }

                Spacer()

                if let warning = viewModel.hotkeyWarning {
                    Text(warning)
                        .font(.caption2)
                        .foregroundColor(.orange)
                        .multilineTextAlignment(.trailing)
                }

                Button("User Manual (PDF)") {
                    viewModel.onOpenManual?()
                }
            }

            HStack(spacing: 10) {
                ForEach(KeyboardMode.allCases, id: \.rawValue) { mode in
                    modeButton(for: mode)
                }
            }
        }
        .padding(14)
        .background(Color(nsColor: .controlBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 10).stroke(Color.gray.opacity(0.22), lineWidth: 1))
        .cornerRadius(10)
    }

    private var statusLine: String {
        switch viewModel.currentMode {
        case .english:
            return "Status: Off (English pass-through)"
        case .amharic:
            return viewModel.isTapActive
                ? "Status: Amharic Keyboard Active (Ctrl + Option + A)"
                : "Status: Amharic Selected (Waiting for Accessibility Permission)"
        case .unicode:
            return viewModel.isTapActive
                ? "Status: Unicode All-Languages Active (Ctrl + Option + Y)"
                : "Status: Unicode Selected (Waiting for Accessibility Permission)"
        }
    }

    private func modeButton(for mode: KeyboardMode) -> some View {
        let isSelected = viewModel.currentMode == mode
        let accent: Color = {
            switch mode {
            case .english: return .gray
            case .amharic: return Color(red: 0.11, green: 0.31, blue: 0.85)
            case .unicode: return Color(red: 0.06, green: 0.46, blue: 0.43)
            }
        }()

        return Button {
            viewModel.onSelectMode?(mode)
        } label: {
            HStack(spacing: 10) {
                Text(mode.badgeText)
                    .font(.system(size: 13, weight: .bold))
                    .foregroundColor(.white)
                    .frame(width: 28, height: 24)
                    .background(accent)
                    .cornerRadius(6)

                VStack(alignment: .leading, spacing: 1) {
                    Text(mode.title)
                        .font(.subheadline.weight(.semibold))
                        .foregroundColor(.primary)
                    Text(mode.subtitle)
                        .font(.caption2)
                        .foregroundColor(.secondary)
                }
                Spacer()
            }
            .padding(.horizontal, 12)
            .padding(.vertical, 8)
            .background(isSelected ? accent.opacity(0.12) : Color(nsColor: .textBackgroundColor))
            .overlay(
                RoundedRectangle(cornerRadius: 8)
                    .stroke(isSelected ? accent : Color.gray.opacity(0.28), lineWidth: isSelected ? 1.8 : 1)
            )
            .cornerRadius(8)
        }
        .buttonStyle(.plain)
    }

    private var scratchpadCard: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack {
                Text("Quick Test Pad — click below and type (e.g. selam, TienaysTlN, mel'ak, '1)")
                    .font(.caption.weight(.semibold))
                    .foregroundColor(.secondary)
                Spacer()
                Button("Clear") {
                    viewModel.scratchpadText = ""
                }
                .font(.caption)
            }

            TextEditor(text: $viewModel.scratchpadText)
                .font(.system(size: 17))
                .frame(height: 68)
                .padding(4)
                .background(Color(nsColor: .textBackgroundColor))
                .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.gray.opacity(0.28), lineWidth: 1))
                .cornerRadius(6)
        }
        .padding(12)
        .background(Color(nsColor: .controlBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 10).stroke(Color.gray.opacity(0.22), lineWidth: 1))
        .cornerRadius(10)
    }

    private var guideCard: some View {
        VStack(spacing: 10) {
            HStack {
                Picker("", selection: $selectedTab) {
                    ForEach(GuideTab.allCases) { tab in
                        Text(tab.rawValue).tag(tab)
                    }
                }
                .pickerStyle(.segmented)

                Spacer(minLength: 16)

                HStack {
                    Image(systemName: "magnifyingglass")
                        .foregroundColor(.secondary)
                    TextField("Search key or letter…", text: $viewModel.searchText)
                        .textFieldStyle(.plain)
                        .frame(width: 180)
                }
                .padding(.horizontal, 8)
                .padding(.vertical, 5)
                .background(Color(nsColor: .textBackgroundColor))
                .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.gray.opacity(0.28), lineWidth: 1))
                .cornerRadius(6)
            }

            Group {
                switch selectedTab {
                case .rules:
                    rulesTab
                case .amharic:
                    amharicLettersTab
                case .punctuation:
                    punctuationTab
                case .unicode:
                    unicodeTab
                }
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity)
        }
        .padding(14)
        .background(Color(nsColor: .controlBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 10).stroke(Color.gray.opacity(0.22), lineWidth: 1))
        .cornerRadius(10)
    }

    private var rulesTab: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 10) {
                ruleBox(
                    title: "1. Basic Phonetic Matching",
                    body: "Consonants default to the 6th (ሳድስ) order until followed by a vowel (e, u, i, a, ie, o).",
                    example: "selam → ሰላም   |   TienaysTlN → ጤናይስጥልኝ",
                    tint: Color.blue
                )
                ruleBox(
                    title: "2. Capital Letters & Double Keys",
                    body: "Use Capitals (T → ጥ, N → ኝ, H → ሕ, C → ጭ, S → ጽ, Z → ዥ, K → ኽ, P → ጵ), or hit the key twice (ss → ሥ, SS → ፅ, hh → ኅ).",
                    example: "sselam → ሠላም   |   SSeHey → ፀሐይ",
                    tint: Color.gray
                )
                ruleBox(
                    title: "3. Extra Letters (Labiovelars after 'u')",
                    body: "Type an extra vowel after 'u' (ua, ue, ui, uu, uie) for ዘመደ-* letters.",
                    example: "mua → ሟ   |   guie → ጔ   |   qua → ቋ",
                    tint: Color.gray
                )
                ruleBox(
                    title: "4. Apostrophe (') Syllable Separator & Numbers",
                    body: "Separate a 6th-order letter from a following vowel with '. Prefix digits with ' in Amharic mode ('1 → ፩), or type '' twice for a literal apostrophe.",
                    example: "gebr'iel → ገብርኤል   |   mel'ak → መልአክ   |   m'eeraf → ምዕራፍ   |   '' → '",
                    tint: Color.gray
                )
                ruleBox(
                    title: "5. Amharic vs. Unicode (All Languages) Mode",
                    body: "Amharic mode (Ctrl+Option+A) restricts typing to standard Amharic. Unicode mode (Ctrl+Option+Y) enables Awngi, Blin, Bench, Ge'ez cantillation, Me'en, Oromo/Sidama, Sebatbeit, Tigrinya, and direct numerals (1 → ፩).",
                    example: "Ge → ጘ   |   moa → ⶁ   |   Qe → ቐ   |   _1 → ᎐   |   10000 → ፼",
                    tint: Color.teal
                )
            }
            .padding(2)
        }
    }

    private func ruleBox(title: String, body: String, example: String, tint: Color) -> some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(title).font(.headline)
            Text(body).font(.subheadline).foregroundColor(.secondary)
            Text(example).font(.system(size: 14, weight: .semibold)).padding(.top, 2)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(12)
        .background(tint.opacity(0.06))
        .overlay(RoundedRectangle(cornerRadius: 8).stroke(tint.opacity(0.25), lineWidth: 1))
        .cornerRadius(8)
    }

    private var amharicLettersTab: some View {
        let query = viewModel.searchText.trimmingCharacters(in: .whitespacesAndNewlines)
        let families = viewModel.config.amharic.families.filter { fam in
            guard !query.isEmpty else { return true }
            if fam.name.localizedCaseInsensitiveContains(query) { return true }
            return fam.entries.contains {
                $0.char.localizedCaseInsensitiveContains(query) ||
                $0.keysDisplay.localizedCaseInsensitiveContains(query)
            }
        }

        return ScrollView {
            LazyVStack(spacing: 6) {
                ForEach(families) { fam in
                    HStack(alignment: .center, spacing: 8) {
                        Text(fam.name)
                            .font(.subheadline.weight(.bold))
                            .frame(width: 68, alignment: .leading)

                        ForEach(1...7, id: \.self) { order in
                            let entry = fam.entries.first { $0.order == order }
                            VStack(spacing: 1) {
                                Text(entry?.char ?? "")
                                    .font(.system(size: 15, weight: .semibold))
                                Text(entry?.keysDisplay ?? "")
                                    .font(.system(size: 10, design: .monospaced))
                                    .foregroundColor(.secondary)
                            }
                            .frame(maxWidth: .infinity)
                        }

                        let extras = fam.entries.filter { ($0.order ?? 0) >= 8 }
                        Text(extras.map { "\($0.char) \($0.keysDisplay)" }.joined(separator: "  "))
                            .font(.system(size: 11))
                            .frame(width: 210, alignment: .leading)
                    }
                    .padding(.horizontal, 10)
                    .padding(.vertical, 6)
                    .background(Color(nsColor: .textBackgroundColor))
                    .cornerRadius(6)
                }
            }
        }
    }

    private var punctuationTab: some View {
        let query = viewModel.searchText.trimmingCharacters(in: .whitespacesAndNewlines)
        let allPunct = viewModel.config.amharic.punctuation + [
            MappingEntry(order: nil, keys: ["?"], char: "፧", description: "Ge'ez question mark (Unicode mode)"),
            MappingEntry(order: nil, keys: [":+"], char: "፠", description: "Ge'ez section mark (Unicode mode)"),
            MappingEntry(order: nil, keys: [":#"], char: "፨", description: "Ge'ez paragraph separator (Unicode mode)")
        ]
        let filteredPunct = allPunct.filter {
            query.isEmpty ||
            $0.char.localizedCaseInsensitiveContains(query) ||
            $0.keysDisplay.localizedCaseInsensitiveContains(query) ||
            ($0.description?.localizedCaseInsensitiveContains(query) ?? false)
        }

        let filteredNums = viewModel.config.amharic.numbers.filter {
            query.isEmpty ||
            $0.char.localizedCaseInsensitiveContains(query) ||
            $0.keysDisplay.localizedCaseInsensitiveContains(query)
        }

        return HStack(spacing: 12) {
            List {
                ForEach(filteredPunct) { p in
                    HStack {
                        Text(p.char).font(.title3).frame(width: 34)
                        Text(p.keysDisplay).font(.system(.body, design: .monospaced)).frame(width: 66, alignment: .leading)
                        Text(p.description ?? "").foregroundColor(.secondary)
                    }
                }
            }
            List {
                ForEach(filteredNums) { n in
                    let amKey = n.keysDisplay
                    let uniKey = amKey.hasPrefix("'") ? String(amKey.dropFirst()) : amKey
                    HStack {
                        Text(n.char).font(.title3).frame(width: 44)
                        Text("Amharic: \(amKey)").font(.system(.caption, design: .monospaced)).frame(maxWidth: .infinity, alignment: .leading)
                        Text("Unicode: \(uniKey)").font(.system(.caption, design: .monospaced)).frame(maxWidth: .infinity, alignment: .leading)
                    }
                }
            }
        }
    }

    private var unicodeTab: some View {
        let query = viewModel.searchText.trimmingCharacters(in: .whitespacesAndNewlines)
        let groups = viewModel.config.unicodeExtensions.groups.filter {
            !$0.name.localizedCaseInsensitiveContains("Direct Numbers")
        }

        return ScrollView {
            LazyVStack(alignment: .leading, spacing: 10) {
                ForEach(groups) { group in
                    let entries = group.entries.filter { entry in
                        if entry.keys == ["_"] { return false }
                        guard !query.isEmpty else { return true }
                        return group.name.localizedCaseInsensitiveContains(query) ||
                            entry.char.localizedCaseInsensitiveContains(query) ||
                            entry.keysDisplay.localizedCaseInsensitiveContains(query)
                    }

                    if !entries.isEmpty {
                        VStack(alignment: .leading, spacing: 6) {
                            Text(group.name)
                                .font(.subheadline.weight(.bold))
                                .foregroundColor(Color(red: 0.06, green: 0.46, blue: 0.43))

                            LazyVGrid(columns: [GridItem(.adaptive(minimum: 62), spacing: 6)], spacing: 6) {
                                ForEach(entries) { entry in
                                    VStack(spacing: 1) {
                                        Text(entry.char).font(.system(size: 16, weight: .semibold))
                                        Text(entry.keysDisplay)
                                            .font(.system(size: 10, design: .monospaced))
                                            .foregroundColor(.secondary)
                                    }
                                    .frame(maxWidth: .infinity)
                                    .padding(.vertical, 4)
                                    .background(Color(nsColor: .textBackgroundColor))
                                    .cornerRadius(6)
                                }
                            }
                        }
                        .padding(10)
                        .background(Color.teal.opacity(0.05))
                        .cornerRadius(8)
                    }
                }
            }
        }
    }
}
