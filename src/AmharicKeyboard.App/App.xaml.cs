using System.Threading;
using System.Windows;
using AmharicKeyboard.App.Services;
using AmharicKeyboard.App.Views;
using AmharicKeyboard.Core.Engine;
using AmharicKeyboard.Core.Models;

namespace AmharicKeyboard.App;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = @"Local\AmharicPhoneticKeyboard_SingleInstance_Mutex";

    private Mutex? _instanceMutex;
    private PhoneticStateMachine? _stateMachine;
    private GlobalKeyboardHookService? _hookService;
    private TrayIconService? _trayService;
    private HotkeyService? _hotkeyService;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            System.Windows.MessageBox.Show(
                "Amharic Phonetic Keyboard is already running in the system tray.",
                "Amharic Phonetic Keyboard",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        var config = MappingLoader.LoadEmbedded();
        _stateMachine = new PhoneticStateMachine(config)
        {
            Mode = KeyboardMode.Amharic
        };

        var injector = new TextInjector();
        _hookService = new GlobalKeyboardHookService(_stateMachine, injector);
        _hookService.Start();

        _trayService = new TrayIconService();
        _trayService.UpdateMode(_stateMachine.Mode);

        _hotkeyService = new HotkeyService();
        _hotkeyService.ToggleAmharicPressed += () =>
        {
            var next = _stateMachine.Mode == KeyboardMode.Amharic
                ? KeyboardMode.English
                : KeyboardMode.Amharic;
            SetMode(next);
        };
        _hotkeyService.ToggleUnicodePressed += () =>
        {
            var next = _stateMachine.Mode == KeyboardMode.Unicode
                ? KeyboardMode.English
                : KeyboardMode.Unicode;
            SetMode(next);
        };

        _mainWindow = new MainWindow(config);
        _mainWindow.SetModeDisplay(_stateMachine.Mode);
        _mainWindow.ModeRequested += SetMode;
        _mainWindow.MinimizedToTray += () =>
            _trayService.ShowBalloon("Amharic Keyboard", "Running in the system tray. Use Ctrl+Alt+A or Ctrl+Alt+Y to switch modes.");

        if (!_hotkeyService.AmharicHotkeyRegistered || !_hotkeyService.UnicodeHotkeyRegistered)
        {
            var failed = new List<string>();
            if (!_hotkeyService.AmharicHotkeyRegistered) failed.Add("Ctrl+Alt+A");
            if (!_hotkeyService.UnicodeHotkeyRegistered) failed.Add("Ctrl+Alt+Y");
            _mainWindow.SetHotkeyWarning($"Global hotkey unavailable (in use by another app): {string.Join(", ", failed)}");
        }

        _trayService.ModeSelected += SetMode;
        _trayService.OpenGuideRequested += () => _mainWindow.ShowAndActivate();
        _trayService.ExitRequested += ExitApplication;

        _mainWindow.Show();
    }

    private void SetMode(KeyboardMode mode)
    {
        if (_stateMachine is null) return;

        _stateMachine.Mode = mode;
        _trayService?.UpdateMode(mode);
        _mainWindow?.SetModeDisplay(mode);
    }

    private void ExitApplication()
    {
        if (_mainWindow is not null)
        {
            _mainWindow.AllowExit = true;
            _mainWindow.Close();
        }

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _hookService?.Dispose();
        _trayService?.Dispose();
        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();

        base.OnExit(e);
    }
}
