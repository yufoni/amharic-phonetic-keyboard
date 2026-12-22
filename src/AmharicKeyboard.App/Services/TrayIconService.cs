using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using AmharicKeyboard.App.Native;
using AmharicKeyboard.Core.Models;

namespace AmharicKeyboard.App.Services;

/// <summary>
/// Manages the Windows system tray icon and mode-switching context menu.
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _englishItem;
    private readonly ToolStripMenuItem _amharicItem;
    private readonly ToolStripMenuItem _unicodeItem;
    private IntPtr _currentIconHandle;
    private bool _disposed;

    public event Action<KeyboardMode>? ModeSelected;
    public event Action? OpenGuideRequested;
    public event Action? ExitRequested;

    public TrayIconService()
    {
        var menu = new ContextMenuStrip();

        _englishItem = new ToolStripMenuItem("Off (English)") { CheckOnClick = false };
        _englishItem.Click += (_, _) => ModeSelected?.Invoke(KeyboardMode.English);

        _amharicItem = new ToolStripMenuItem("Amharic Keyboard (Ctrl+Alt+A)") { CheckOnClick = false };
        _amharicItem.Click += (_, _) => ModeSelected?.Invoke(KeyboardMode.Amharic);

        _unicodeItem = new ToolStripMenuItem("Unicode Keyboard — All Languages (Ctrl+Alt+Y)") { CheckOnClick = false };
        _unicodeItem.Click += (_, _) => ModeSelected?.Invoke(KeyboardMode.Unicode);

        var openGuideItem = new ToolStripMenuItem("Open Typing Guide & Test Pad");
        openGuideItem.Font = new Font(openGuideItem.Font, FontStyle.Bold);
        openGuideItem.Click += (_, _) => OpenGuideRequested?.Invoke();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(_englishItem);
        menu.Items.Add(_amharicItem);
        menu.Items.Add(_unicodeItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(openGuideItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => OpenGuideRequested?.Invoke();
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                // Cycle English <-> Amharic on quick left-click; if Unicode is active, switch to English.
                var next = CurrentMode == KeyboardMode.English
                    ? KeyboardMode.Amharic
                    : KeyboardMode.English;
                ModeSelected?.Invoke(next);
            }
        };

        UpdateMode(KeyboardMode.Amharic);
    }

    public KeyboardMode CurrentMode { get; private set; }

    public void UpdateMode(KeyboardMode mode)
    {
        CurrentMode = mode;
        _englishItem.Checked = mode == KeyboardMode.English;
        _amharicItem.Checked = mode == KeyboardMode.Amharic;
        _unicodeItem.Checked = mode == KeyboardMode.Unicode;

        _notifyIcon.Text = mode switch
        {
            KeyboardMode.English => "Amharic Keyboard — Off (English)",
            KeyboardMode.Amharic => "Amharic Keyboard — Amharic Active (Ctrl+Alt+A)",
            KeyboardMode.Unicode => "Amharic Keyboard — Unicode All Languages (Ctrl+Alt+Y)",
            _ => "Amharic Keyboard"
        };

        SwapIcon(mode);
    }

    public void ShowBalloon(string title, string message)
    {
        _notifyIcon.ShowBalloonTip(2000, title, message, ToolTipIcon.Info);
    }

    private void SwapIcon(KeyboardMode mode)
    {
        var (bg, label, fontSize) = mode switch
        {
            KeyboardMode.English => (Color.FromArgb(71, 85, 105), "EN", 12f),
            KeyboardMode.Amharic => (Color.FromArgb(29, 78, 216), "አ", 17f),
            KeyboardMode.Unicode => (Color.FromArgb(15, 118, 110), "ሀ+", 12.5f),
            _ => (Color.FromArgb(71, 85, 105), "EN", 12f)
        };

        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            using var brush = new SolidBrush(bg);
            using var path = CreateRoundedRect(new Rectangle(1, 1, 30, 30), 7);
            g.FillPath(brush, path);

            using var font = new Font("Ebrima", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            using var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(label, font, textBrush, new RectangleF(0, 1, 32, 31), sf);
        }

        IntPtr hIcon = bitmap.GetHicon();
        var oldHandle = _currentIconHandle;
        _currentIconHandle = hIcon;
        _notifyIcon.Icon = Icon.FromHandle(hIcon);

        if (oldHandle != IntPtr.Zero)
            Win32Interop.DestroyIcon(oldHandle);
    }

    private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();

        if (_currentIconHandle != IntPtr.Zero)
        {
            Win32Interop.DestroyIcon(_currentIconHandle);
            _currentIconHandle = IntPtr.Zero;
        }
    }
}
