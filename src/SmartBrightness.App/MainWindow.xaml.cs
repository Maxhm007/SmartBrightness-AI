using System.ComponentModel;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Security;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using SmartBrightness.Core;
using Forms = System.Windows.Forms;

namespace SmartBrightness.App;

public partial class MainWindow : Window
{
    private static readonly TimeSpan SamplingInterval = TimeSpan.FromSeconds(5);
    private const string StartupRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupPreferenceKeyPath = @"Software\SmartBrightnessAI";
    private const string StartupRunValueName = "SmartBrightnessAI";
    private const string StartupPreferenceValueName = "StartupPreferenceConfigured";
    private readonly WindowsBrightnessController _brightnessController = new();
    private readonly LocalSettingsStore _settingsStore = new();
    private readonly WebcamSampler _webcamSampler = new();
    private readonly ScreenContentSampler _screenSampler = new();
    private readonly CancellationTokenSource _updateCancellation = new();
    private readonly BackgroundUpdateService _updateService;
    private readonly bool _startInTray;
    private Forms.NotifyIcon? _trayIcon;
    private Forms.ToolStripMenuItem? _trayAutoItem;
    private CancellationTokenSource? _automaticCancellation;
    private Task? _automaticLoop;
    private int? _cameraIndex;
    private int _preferredCameraIndex;
    private int _supportedDisplayCount;
    private bool _isLoaded;
    private bool _allowClose;
    private bool _automaticEnabledAtStartup;
    private bool _webcamEnabled;

    public MainWindow(bool startInTray = false)
    {
        _startInTray = startInTray;
        InitializeComponent();
        _updateService = new BackgroundUpdateService(StartUpdateInstaller);
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (_startInTray) HideToTray();
        _ = _updateService.RunAsync(_updateCancellation.Token);
        _ = RegisterApplicationRestart(null, 0);
        try
        {
            var settings = await _settingsStore.LoadSettingsAsync();
            _automaticEnabledAtStartup = settings.AutomaticEnabled;
            BrightnessSlider.Minimum = settings.Minimum;
            BrightnessSlider.Maximum = settings.Maximum;
            BrightnessSlider.Value = settings.Brightness;
            OpacitySlider.Value = settings.WindowOpacity * 100;
            EyeProtectionMode.IsChecked = settings.EyeProtectionEnabled;
            UpdateEyeProtectionLabel();
            _webcamEnabled = settings.WebcamEnabled;
            CameraMode.IsChecked = _webcamEnabled;
            UpdateWebcamLabel();
            UpdateWebcamStatus();
            _preferredCameraIndex = settings.CameraIndex;
            InitializeTrayIcon();
            ConfigureStartupPreference();
            var displays = await _brightnessController.DetectAsync();
            _supportedDisplayCount = displays.Count;
            StatusText.Text = displays.Count == 0
                ? "No supported internal display found. Brightness control is unavailable."
                : $"Ready · {displays.Count} internal display(s) support brightness control.";
            _isLoaded = true;
        }
        catch (Exception ex) when (ex is ManagementException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException or IOException)
        {
            StatusText.Text = "Display diagnostics unavailable. Brightness control may not be supported.";
            InitializeTrayIcon();
            _isLoaded = true;
        }

        if (_automaticEnabledAtStartup)
        {
            AutoMode.IsChecked = true;
            await AutoMode_ClickAsync();
        }
    }

    private void ConfigureStartupPreference()
    {
        try
        {
            using var preferences = Registry.CurrentUser.CreateSubKey(StartupPreferenceKeyPath, writable: true);
            if (preferences?.GetValue(StartupPreferenceValueName) is not int)
            {
                SetRunAtSignIn(true);
                preferences?.SetValue(StartupPreferenceValueName, 1, RegistryValueKind.DWord);
            }
            StartAtLoginToggle.IsChecked = IsRunAtSignInEnabled();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            StatusText.Text = "Could not read or save the Windows sign-in preference.";
        }
    }

    private void StartAtLogin_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isLoaded || StartAtLoginToggle.IsChecked is not { } enabled) return;
        try
        {
            SetRunAtSignIn(enabled);
            using var preferences = Registry.CurrentUser.CreateSubKey(StartupPreferenceKeyPath, writable: true);
            preferences?.SetValue(StartupPreferenceValueName, 1, RegistryValueKind.DWord);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            StartAtLoginToggle.IsChecked = !enabled;
            StatusText.Text = "Could not change the Windows sign-in preference.";
        }
    }

    private static bool IsRunAtSignInEnabled()
    {
        using var runKey = Registry.CurrentUser.OpenSubKey(StartupRunKeyPath, writable: false);
        return runKey?.GetValue(StartupRunValueName) is string command &&
               command.Contains("--background", StringComparison.OrdinalIgnoreCase);
    }

    private static void SetRunAtSignIn(bool enabled)
    {
        using var runKey = Registry.CurrentUser.CreateSubKey(StartupRunKeyPath, writable: true)
            ?? throw new IOException("Could not open the current user's sign-in startup settings.");
        if (!enabled)
        {
            runKey.DeleteValue(StartupRunValueName, throwOnMissingValue: false);
            return;
        }

        var executablePath = Environment.ProcessPath
            ?? throw new IOException("Could not determine the application executable path.");
        runKey.SetValue(StartupRunValueName, $"\"{executablePath}\" --background", RegistryValueKind.String);
    }

    private void InitializeTrayIcon()
    {
        if (_trayIcon is not null) return;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open SmartBrightness AI", null, (_, _) => RestoreWindow());
        _trayAutoItem = new Forms.ToolStripMenuItem("Automatic brightness")
        {
            CheckOnClick = false,
            Checked = _automaticCancellation is not null
        };
        _trayAutoItem.Click += async (_, _) =>
        {
            AutoMode.IsChecked = _automaticCancellation is null;
            await AutoMode_ClickAsync();
        };
        menu.Items.Add(_trayAutoItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, async (_, _) => await ExitAsync());
        var executablePath = Environment.ProcessPath;
        var appIcon = executablePath is not null ? System.Drawing.Icon.ExtractAssociatedIcon(executablePath) : null;
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = appIcon ?? System.Drawing.SystemIcons.Application,
            Text = "SmartBrightness AI",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => RestoreWindow();
    }

    private void BrightnessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (BrightnessValue is not null) BrightnessValue.Text = $"{GetEffectiveBrightness(e.NewValue):0}%";
    }

    private double GetEffectiveBrightness(double requestedBrightness)
    {
        var minimum = BrightnessSlider?.Minimum ?? 10;
        var maximum = BrightnessSlider?.Maximum ?? 100;
        var boundedBrightness = Math.Clamp(requestedBrightness, minimum, maximum);
        return EyeProtectionMode?.IsChecked == true
            ? Math.Max(minimum, boundedBrightness * 0.9)
            : boundedBrightness;
    }

    private void UpdateEyeProtectionLabel() =>
        EyeProtectionMode.Content = EyeProtectionMode.IsChecked == true ? "Eye protection on · 10% dimmer" : "Eye protection off";

    private async void EyeProtectionMode_Click(object sender, RoutedEventArgs e)
    {
        UpdateEyeProtectionLabel();
        BrightnessValue.Text = $"{GetEffectiveBrightness(BrightnessSlider.Value):0}%";
        if (!_isLoaded) return;

        var enabled = EyeProtectionMode.IsChecked == true;
        try
        {
            var settings = await _settingsStore.LoadSettingsAsync();
            await _settingsStore.SaveSettingsAsync(settings with { EyeProtectionEnabled = enabled });
            var applied = _supportedDisplayCount > 0 && await ApplyBrightnessAsync(BrightnessSlider.Value, null, null);
            StatusText.Text = applied
                ? enabled ? "Eye protection on · brightness reduced by 10%." : "Eye protection off · normal brightness."
                : "Eye protection preference saved; no supported display was changed.";
        }
        catch (Exception ex) when (ex is ManagementException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException or IOException)
        {
            StatusText.Text = "Could not apply the eye-protection brightness setting.";
        }
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        await StopAutomaticAsync(persistPreference: true);
        AutoMode.IsChecked = false;
        var decision = new BrightnessEngine().Update(new SensorSnapshot(null, null, null, DateTimeOffset.Now), BrightnessSlider.Value);
        try { await ApplyBrightnessAsync(decision.Target, null, null); }
        catch (Exception ex) when (ex is ManagementException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException or IOException)
        {
            StatusText.Text = "Windows could not change brightness on the selected display.";
        }
    }

    private async void AutoMode_Click(object sender, RoutedEventArgs e) => await AutoMode_ClickAsync();

    private async Task AutoMode_ClickAsync()
    {
        if (!_isLoaded) return;
        if (AutoMode.IsChecked == true)
            await StartAutomaticAsync();
        else
            await StopAutomaticAsync(persistPreference: true);
    }

    private async void CameraMode_Click(object sender, RoutedEventArgs e)
    {
        if (!_isLoaded) return;
        var previous = _webcamEnabled;
        var enabled = CameraMode.IsChecked == true;
        try
        {
            if (_automaticCancellation is not null)
                await StopAutomaticAsync(persistPreference: false);

            _webcamEnabled = enabled;
            _cameraIndex = null;
            var settings = await _settingsStore.LoadSettingsAsync();
            await _settingsStore.SaveSettingsAsync(settings with { WebcamEnabled = enabled, CameraIndex = _preferredCameraIndex });
            UpdateWebcamLabel();
            UpdateWebcamStatus();

            if (AutoMode.IsChecked == true)
                await StartAutomaticAsync();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _webcamEnabled = previous;
            CameraMode.IsChecked = previous;
            UpdateWebcamLabel();
            UpdateWebcamStatus();
            StatusText.Text = "Could not save the webcam preference.";
        }
    }

    private void UpdateWebcamLabel() => CameraMode.Content = _webcamEnabled ? "Webcam on" : "Webcam off";

    private void UpdateWebcamStatus()
    {
        CameraStatus.Text = !_webcamEnabled
            ? "Webcam off · Auto uses screen and time. Camera activity light stays off."
            : _automaticCancellation is null
                ? "Webcam enabled · sampled only while Auto is on; its activity light may illuminate."
                : _cameraIndex is { } index
                    ? $"Camera {index + 1} · sampled every five seconds; activity light may illuminate."
                    : "Webcam enabled · no camera found; Auto uses screen and time.";
    }

    private async Task StartAutomaticAsync()
    {
        if (_automaticCancellation is not null) return;
        var automaticCancellation = new CancellationTokenSource();
        _automaticCancellation = automaticCancellation;
        var cancellationToken = automaticCancellation.Token;
        AutoMode.IsEnabled = false;
        StatusText.Text = _webcamEnabled ? "Checking display and webcam support…" : "Checking display support…";
        try
        {
            _supportedDisplayCount = (await _brightnessController.DetectAsync(cancellationToken)).Count;
            if (_supportedDisplayCount == 0)
            {
                await StopAutomaticAsync(persistPreference: false);
                AutoMode.IsChecked = false;
                StatusText.Text = "Automatic mode needs a supported internal display.";
                return;
            }

            if (_webcamEnabled && _cameraIndex is null)
                _cameraIndex = await _webcamSampler.FindFirstAvailableAsync(_preferredCameraIndex, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (_cameraIndex is { } selectedCamera) _preferredCameraIndex = selectedCamera;

            UpdateWebcamStatus();
            ScreenStatus.Text = "Screen luminance sampled across connected displays every five seconds.";
            var settings = await _settingsStore.LoadSettingsAsync();
            await _settingsStore.SaveSettingsAsync(settings with { AutomaticEnabled = true, CameraIndex = _cameraIndex ?? settings.CameraIndex, WindowOpacity = OpacitySlider.Value / 100, WebcamEnabled = _webcamEnabled }, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (_trayAutoItem is not null)
            {
                _trayAutoItem.Checked = true;
                _trayAutoItem.Text = "Pause automatic brightness";
            }
            AutoMode.Content = "Auto on";
            StatusText.Text = "Automatic brightness is on · sampling every five seconds.";
            _automaticLoop = RunAutomaticLoopAsync(_automaticCancellation.Token);
        }
        catch (OperationCanceledException)
        {
            await StopAutomaticAsync(persistPreference: false);
            AutoMode.IsChecked = false;
            StatusText.Text = "Automatic mode stopped.";
        }
        catch (Exception ex) when (ex is ManagementException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException or IOException)
        {
            await StopAutomaticAsync(persistPreference: false);
            AutoMode.IsChecked = false;
            StatusText.Text = "Automatic mode could not access a supported display.";
        }
        finally
        {
            AutoMode.IsEnabled = true;
            if (_automaticCancellation is null) AutoMode.Content = "Auto off";
        }
    }

    private async Task RunAutomaticLoopAsync(CancellationToken cancellationToken)
    {
        var engine = new BrightnessEngine();
        var firstSample = true;
        while (!cancellationToken.IsCancellationRequested)
        {
            var cycleStarted = Stopwatch.GetTimestamp();
            try
            {
                var cameraTask = _webcamEnabled && _cameraIndex is { } index
                    ? _webcamSampler.SampleAsync(index, cancellationToken)
                    : Task.FromResult(new WebcamSample(null, null, "Webcam sensing disabled"));
                var screenTask = _screenSampler.SampleAsync(cancellationToken, GetWindowBounds());
                await Task.WhenAll(cameraTask, screenTask);
                cancellationToken.ThrowIfCancellationRequested();

                var camera = await cameraTask;
                var screenLuminance = await screenTask;
                if (!_webcamEnabled)
                {
                    CameraStatus.Text = "Webcam off · Auto uses screen and time. Camera activity light stays off.";
                }
                else if (camera.Luminance is null && _cameraIndex is not null)
                {
                    _cameraIndex = null;
                    CameraStatus.Text = "Camera unavailable or permission denied; using remaining sensors.";
                }
                else
                {
                    CameraStatus.Text = camera.Luminance is { } value
                        ? $"Room light estimate · {value:0}% · camera exposure may affect the reading."
                        : "Camera unavailable; using remaining sensors.";
                }
                ScreenStatus.Text = screenLuminance is { } content
                    ? $"Screen average · {content:0}% luminance across displays."
                    : "Screen sampling unavailable; using remaining sensors.";

                double? screenRecommendation = screenLuminance is { } level ? SensorRecommendations.FromScreenLuminance(level) : null;
                var timePreference = SensorRecommendations.FromTimeOfDay(DateTime.Now);
                var decision = engine.Update(new SensorSnapshot(camera.Luminance, screenRecommendation, timePreference, DateTimeOffset.Now));
                if (firstSample || decision.Changed)
                {
                    var applied = await ApplyBrightnessAsync(decision.Target, camera.Luminance, screenLuminance, cancellationToken);
                    firstSample = false;
                    if (!applied)
                    {
                        StatusText.Text = "No supported display is currently available; automatic mode will retry.";
                        await Task.Delay(SamplingInterval, cancellationToken);
                        continue;
                    }
                }
                var eyeProtectionState = EyeProtectionMode.IsChecked == true ? " · eye protection on" : string.Empty;
                StatusText.Text = $"Automatic brightness is on · next sample in five seconds{eyeProtectionState} · {decision.Reason}.";
                await DelayUntilNextSampleAsync(cycleStarted, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
            {
                StatusText.Text = "A sensor or display failed. Automatic mode will retry in five seconds.";
                try { await Task.Delay(SamplingInterval, cancellationToken); }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
            }
        }
    }

    private static Task DelayUntilNextSampleAsync(long cycleStarted, CancellationToken cancellationToken)
    {
        var remaining = SamplingInterval - Stopwatch.GetElapsedTime(cycleStarted);
        return remaining > TimeSpan.Zero ? Task.Delay(remaining, cancellationToken) : Task.CompletedTask;
    }

    private async Task<bool> ApplyBrightnessAsync(double brightness, double? ambientLight, double? screenLuminance, CancellationToken cancellationToken = default)
    {
        var requestedBrightness = Math.Clamp(brightness, BrightnessSlider.Minimum, BrightnessSlider.Maximum);
        var appliedBrightness = GetEffectiveBrightness(requestedBrightness);
        var count = await _brightnessController.SetAllAsync((byte)Math.Round(appliedBrightness), cancellationToken);
        if (count == 0)
        {
            StatusText.Text = "No supported internal display was changed.";
            return false;
        }
        BrightnessValue.Text = $"{appliedBrightness:0}%";
        BrightnessSlider.Value = requestedBrightness;
        var settings = await _settingsStore.LoadSettingsAsync(cancellationToken);
        await _settingsStore.SaveSettingsAsync(settings with
        {
            Brightness = requestedBrightness,
            Minimum = BrightnessSlider.Minimum,
            Maximum = BrightnessSlider.Maximum,
            WindowOpacity = OpacitySlider.Value / 100,
            CameraIndex = _cameraIndex ?? settings.CameraIndex,
            EyeProtectionEnabled = EyeProtectionMode.IsChecked == true,
            WebcamEnabled = _webcamEnabled
        }, cancellationToken);
        await _settingsStore.AppendActivityAsync(appliedBrightness, ambientLight, screenLuminance, cancellationToken);
        if (_automaticCancellation is null) StatusText.Text = $"Brightness applied to {count} internal display(s).";
        return true;
    }

    private async Task StopAutomaticAsync(bool persistPreference = false)
    {
        var cancellation = _automaticCancellation;
        var loop = _automaticLoop;
        _automaticCancellation = null;
        _automaticLoop = null;
        cancellation?.Cancel();
        if (loop is not null)
        {
            try { await loop; }
            catch (OperationCanceledException) { }
        }
        cancellation?.Dispose();
        if (_trayAutoItem is not null)
        {
            _trayAutoItem.Checked = false;
            _trayAutoItem.Text = "Start automatic brightness";
        }
        AutoMode.Content = "Auto off";
        UpdateWebcamStatus();
        ScreenStatus.Text = "Screen is not sampled while automatic mode is off.";
        if (persistPreference && _isLoaded)
        {
            var settings = await _settingsStore.LoadSettingsAsync();
            await _settingsStore.SaveSettingsAsync(settings with { AutomaticEnabled = false });
        }
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        ApplyBackgroundOpacity(e.NewValue / 100);
        if (OpacityValue is not null) OpacityValue.Text = $"{e.NewValue:0}%";
        if (_isLoaded) _ = SaveOpacityAsync();
    }

    private void ApplyBackgroundOpacity(double opacity)
    {
        var alpha = (byte)Math.Round(Math.Clamp(opacity, 0.6, 1) * 255);
        Resources["WindowBackground"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, 16, 20, 29));
        Resources["CardBackground"] = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, 26, 34, 48));
    }

    private async Task SaveOpacityAsync()
    {
        try
        {
            var settings = await _settingsStore.LoadSettingsAsync();
            await _settingsStore.SaveSettingsAsync(settings with { WindowOpacity = OpacitySlider.Value / 100, CameraIndex = _cameraIndex ?? settings.CameraIndex, WebcamEnabled = _webcamEnabled });
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void RestoreWindow()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private System.Drawing.Rectangle? GetWindowBounds()
    {
        var handle = new WindowInteropHelper(this).Handle;
        return handle != IntPtr.Zero && GetWindowRect(handle, out var rect)
            ? System.Drawing.Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom)
            : null;
    }

    private void HideToTray(bool showNotification = false)
    {
        ShowInTaskbar = false;
        Hide();
        if (showNotification) _trayIcon?.ShowBalloonTip(1800, "SmartBrightness AI", "Still running in the notification area.", Forms.ToolTipIcon.Info);
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized) HideToTray();
    }

    private void WindowTitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton != System.Windows.Input.MouseButton.Left) return;
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }
        try { DragMove(); }
        catch (InvalidOperationException) { }
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeWindow_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        MaximizeButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        MaximizeButton.ToolTip = WindowState == WindowState.Maximized ? "Restore" : "Maximize";
    }

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            HideToTray(showNotification: true);
            return;
        }
        _updateCancellation.Cancel();
        _trayIcon?.ContextMenuStrip?.Dispose();
        _trayIcon?.Dispose();
        _trayIcon = null;
    }

    private async Task ExitAsync()
    {
        await StopAutomaticAsync(persistPreference: false);
        _allowClose = true;
        Close();
    }

    private void StartUpdateInstaller(string installerPath)
    {
        _allowClose = true;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS",
                UseShellExecute = true
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or IOException)
        {
            _allowClose = false;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegisterApplicationRestart(string? commandLine, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);
}
