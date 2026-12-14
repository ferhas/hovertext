using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using HoverText.App.Input;
using HoverText.App.Platform;
using HoverText.App.Probing;
using HoverText.App.Ui;
using HoverText.Core.Platform;
using HoverText.Core.Probing;
using HoverText.Core.Settings;

namespace HoverText.App;

public partial class App : System.Windows.Application
{
    private HoverTextController? controller;
    private TrayIconService? trayIcon;
    private JsonSettingsStore? settingsStore;
    private HoverTextSettings settings = HoverTextSettings.CreateDefault();
    private StartupManager? startupManager;
    private SingleInstanceLock? singleInstanceLock;
    private SettingsWindow? settingsWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        System.Windows.Media.RenderOptions.ProcessRenderMode = RenderMode.Default;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        singleInstanceLock = SingleInstanceLock.TryAcquire(@"Local\HoverText.App");
        if (!singleInstanceLock.IsPrimaryInstance)
        {
            Shutdown();
            return;
        }

        settingsStore = new JsonSettingsStore(AppPaths.SettingsFilePath);
        settings = await settingsStore.LoadAsync();

        startupManager = new StartupManager("HoverText");
        TryApplyStartupRegistration(settings.StartWithWindows);

        var overlay = new OverlayWindow();
        var automation = new UiAutomationTextProbeSource();
        var ocr = new CompositeTextProbeSource(
            new WindowsOcrTextProbeSource(),
            new TesseractCliOcrTextProbeSource());
        IMagnifierBackend magnifier = MagnifierBackendFactory.Create(settings);
        var pipeline = new TextProbePipeline(automation, ocr, magnifier);

        controller = new HoverTextController(
            overlay,
            pipeline,
            new UiAutomationHoverTypingProbeSource(),
            magnifier,
            new KeyboardTriggerReader(),
            new CursorPositionProvider(),
            settings);
        controller.Start();

        trayIcon = new TrayIconService(
            settings,
            OpenSettingsWindow,
            ToggleOcr,
            ToggleHoverTyping,
            ToggleStartup,
            () => Shutdown());

        StartupUiPolicy uiPolicy = StartupUiPolicy.CreateDefault();
        if (uiPolicy.ShowTaskbarControlWindow
            || e.Args.Contains("--show-window", StringComparer.OrdinalIgnoreCase)
            || e.Args.Contains("--show-settings", StringComparer.OrdinalIgnoreCase))
        {
            OpenSettingsWindow();
        }
    }

    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        // Keep the tray app alive: a single failed probe or save should not take the reader away from the user.
        ErrorLog.Write("Unhandled UI exception", e.Exception);
        e.Handled = true;
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        ErrorLog.Write("Unobserved task exception", e.Exception);
        e.SetObserved();
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            ErrorLog.Write("Fatal exception", exception);
        }
    }

    private void TryApplyStartupRegistration(bool enabled)
    {
        try
        {
            startupManager?.SetEnabled(enabled);
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Failed to update Start with Windows", ex);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        controller?.Dispose();
        trayIcon?.Dispose();
        singleInstanceLock?.Dispose();
        base.OnExit(e);
    }

    private void OpenSettingsWindow()
    {
        if (settingsStore is null)
        {
            return;
        }

        if (settingsWindow is null)
        {
            settingsWindow = new SettingsWindow(settings, SaveSettingsAsync, StartupUiPolicy.CreateDefault());
            settingsWindow.Closed += (_, _) => settingsWindow = null;
        }

        settingsWindow.LoadSettings(settings);
        settingsWindow.Show();
        if (settingsWindow.WindowState == WindowState.Minimized)
        {
            settingsWindow.WindowState = WindowState.Normal;
        }
        settingsWindow.Activate();
    }

    private async Task SaveSettingsAsync(HoverTextSettings updated)
    {
        if (settingsStore is null || startupManager is null)
        {
            return;
        }

        settings = updated;
        // Apply the new settings immediately; persisting them is best effort.
        controller?.UpdateSettings(settings);
        trayIcon?.UpdateSettings(settings);
        TryApplyStartupRegistration(settings.StartWithWindows);
        try
        {
            await settingsStore.SaveAsync(settings);
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Failed to save settings", ex);
        }
    }

    private async void ToggleOcr()
    {
        await SaveSettingsSafelyAsync(settings with { IsOcrEnabled = !settings.IsOcrEnabled });
    }

    private async void ToggleHoverTyping()
    {
        await SaveSettingsSafelyAsync(settings with { IsHoverTypingEnabled = !settings.IsHoverTypingEnabled });
    }

    private async void ToggleStartup()
    {
        await SaveSettingsSafelyAsync(settings with { StartWithWindows = !settings.StartWithWindows });
    }

    private async Task SaveSettingsSafelyAsync(HoverTextSettings updated)
    {
        try
        {
            await SaveSettingsAsync(updated);
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Failed to apply settings", ex);
        }
    }
}
