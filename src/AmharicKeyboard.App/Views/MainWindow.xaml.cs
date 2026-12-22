using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using AmharicKeyboard.Core.Models;

namespace AmharicKeyboard.App.Views;

public partial class MainWindow : Window
{
    private readonly List<AmharicFamilyRow> _allAmharicRows = [];
    private readonly List<PunctuationRow> _allPunctuationRows = [];
    private readonly List<NumberRow> _allNumberRows = [];
    private readonly List<UnicodeExtensionRow> _allUnicodeRows = [];
    private bool _balloonShownOnce;

    public event Action<KeyboardMode>? ModeRequested;

    public bool AllowExit { get; set; }

    public MainWindow(MappingConfig config)
    {
        InitializeComponent();
        LoadGuideData(config);
        ApplySearchFilter(string.Empty);
        SetModeDisplay(KeyboardMode.Amharic);
    }

    public void SetModeDisplay(KeyboardMode mode)
    {
        EnglishModeRadio.IsChecked = mode == KeyboardMode.English;
        AmharicModeRadio.IsChecked = mode == KeyboardMode.Amharic;
        UnicodeModeRadio.IsChecked = mode == KeyboardMode.Unicode;

        StatusSubtitleText.Text = mode switch
        {
            KeyboardMode.English => "Status: Off (English pass-through)",
            KeyboardMode.Amharic => "Status: Amharic Keyboard Active (Ctrl+Alt+A)",
            KeyboardMode.Unicode => "Status: Unicode All-Languages Keyboard Active (Ctrl+Alt+Y)",
            _ => "Global keyboard hook active"
        };
    }

    public void SetHotkeyWarning(string? warning)
    {
        if (string.IsNullOrWhiteSpace(warning))
        {
            HotkeyWarningText.Visibility = Visibility.Collapsed;
            return;
        }

        HotkeyWarningText.Text = warning;
        HotkeyWarningText.Visibility = Visibility.Visible;
    }

    public void ShowAndActivate()
    {
        if (!IsVisible)
            Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowExit)
        {
            e.Cancel = true;
            Hide();
            if (!_balloonShownOnce)
            {
                _balloonShownOnce = true;
                MinimizedToTray?.Invoke();
            }
            return;
        }

        base.OnClosing(e);
    }

    public event Action? MinimizedToTray;

    private void OnModeRadioClick(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.RadioButton rb && Enum.TryParse<KeyboardMode>(rb.Tag?.ToString(), out var mode))
            ModeRequested?.Invoke(mode);
    }

    private void OnMinimizeToTrayClick(object sender, RoutedEventArgs e) => Close();

    private void OnClearPadClick(object sender, RoutedEventArgs e)
    {
        PracticeTextBox.Clear();
        PracticeTextBox.Focus();
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        ApplySearchFilter(GuideSearchBox.Text.Trim());
    }

    private void LoadGuideData(MappingConfig config)
    {
        foreach (var family in config.Amharic.Families)
        {
            string FormatOrder(int order)
            {
                var entry = family.Entries.FirstOrDefault(x => x.Order == order);
                return entry is null ? string.Empty : $"{entry.Char}  {entry.KeysDisplay}";
            }

            var labiovelars = family.Entries
                .Where(x => x.Order is >= 8)
                .Select(x => $"{x.Char} {x.KeysDisplay}");

            _allAmharicRows.Add(new AmharicFamilyRow(
                family.Name,
                FormatOrder(1),
                FormatOrder(2),
                FormatOrder(3),
                FormatOrder(4),
                FormatOrder(5),
                FormatOrder(6),
                FormatOrder(7),
                string.Join("   ", labiovelars)));
        }

        foreach (var p in config.Amharic.Punctuation)
        {
            _allPunctuationRows.Add(new PunctuationRow(p.Char, p.KeysDisplay, p.Description ?? "Amharic punctuation"));
        }

        _allPunctuationRows.Add(new PunctuationRow("፧", "?", "Ge'ez question mark (Unicode mode)"));
        _allPunctuationRows.Add(new PunctuationRow("፠", ":+", "Ge'ez section mark (Unicode mode)"));
        _allPunctuationRows.Add(new PunctuationRow("፨", ":#", "Ge'ez paragraph separator (Unicode mode)"));

        foreach (var n in config.Amharic.Numbers)
        {
            string amharicKey = n.KeysDisplay;
            string unicodeKey = amharicKey.StartsWith("'", StringComparison.Ordinal) ? amharicKey.Substring(1) : amharicKey;
            _allNumberRows.Add(new NumberRow(n.Char, amharicKey, unicodeKey));
        }

        foreach (var group in config.UnicodeExtensions.Groups)
        {
            if (group.Name.IndexOf("Direct Numbers", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            foreach (var entry in group.Entries)
            {
                if (entry.Keys.Count == 1 && entry.Keys[0] == "_")
                    continue;
                _allUnicodeRows.Add(new UnicodeExtensionRow(group.Name, entry.Char, entry.KeysDisplay));
            }
        }
    }

    private void ApplySearchFilter(string query)
    {
        if (string.IsNullOrEmpty(query))
        {
            AmharicGrid.ItemsSource = _allAmharicRows;
            PunctuationGrid.ItemsSource = _allPunctuationRows;
            NumbersGrid.ItemsSource = _allNumberRows;
            UnicodeExtensionsGrid.ItemsSource = _allUnicodeRows;
            return;
        }

        static bool Contains(string source, string term) =>
            source.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;

        AmharicGrid.ItemsSource = _allAmharicRows
            .Where(r => Contains(r.FamilyName, query) || Contains(r.Order1, query) || Contains(r.Order2, query)
                || Contains(r.Order3, query) || Contains(r.Order4, query) || Contains(r.Order5, query)
                || Contains(r.Order6, query) || Contains(r.Order7, query) || Contains(r.Labiovelars, query))
            .ToList();

        PunctuationGrid.ItemsSource = _allPunctuationRows
            .Where(r => Contains(r.Symbol, query) || Contains(r.Keys, query) || Contains(r.Description, query))
            .ToList();

        NumbersGrid.ItemsSource = _allNumberRows
            .Where(r => Contains(r.Symbol, query) || Contains(r.AmharicKey, query) || Contains(r.UnicodeKey, query))
            .ToList();

        UnicodeExtensionsGrid.ItemsSource = _allUnicodeRows
            .Where(r => Contains(r.GroupName, query) || Contains(r.Symbol, query) || Contains(r.Keys, query))
            .ToList();
    }

    private sealed class AmharicFamilyRow
    {
        public AmharicFamilyRow(
            string familyName,
            string order1,
            string order2,
            string order3,
            string order4,
            string order5,
            string order6,
            string order7,
            string labiovelars)
        {
            FamilyName = familyName;
            Order1 = order1;
            Order2 = order2;
            Order3 = order3;
            Order4 = order4;
            Order5 = order5;
            Order6 = order6;
            Order7 = order7;
            Labiovelars = labiovelars;
        }

        public string FamilyName { get; }
        public string Order1 { get; }
        public string Order2 { get; }
        public string Order3 { get; }
        public string Order4 { get; }
        public string Order5 { get; }
        public string Order6 { get; }
        public string Order7 { get; }
        public string Labiovelars { get; }
    }

    private sealed class PunctuationRow
    {
        public PunctuationRow(string symbol, string keys, string description)
        {
            Symbol = symbol;
            Keys = keys;
            Description = description;
        }

        public string Symbol { get; }
        public string Keys { get; }
        public string Description { get; }
    }

    private sealed class NumberRow
    {
        public NumberRow(string symbol, string amharicKey, string unicodeKey)
        {
            Symbol = symbol;
            AmharicKey = amharicKey;
            UnicodeKey = unicodeKey;
        }

        public string Symbol { get; }
        public string AmharicKey { get; }
        public string UnicodeKey { get; }
    }

    private sealed class UnicodeExtensionRow
    {
        public UnicodeExtensionRow(string groupName, string symbol, string keys)
        {
            GroupName = groupName;
            Symbol = symbol;
            Keys = keys;
        }

        public string GroupName { get; }
        public string Symbol { get; }
        public string Keys { get; }
    }
}
