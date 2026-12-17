using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Snowverlay.Core;
using Forms = System.Windows.Forms;

namespace Snowverlay;

public partial class App : Application
{
    private const string InstanceName = @"Local\PunkScience.Snowverlay";
    private readonly List<OverlayWindow> overlays = [];
    private readonly List<(EventWaitHandle Event, RegisteredWaitHandle Wait)> commands = [];
    private readonly SettingsStore store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Snowverlay", "settings.json"));
    private readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false });
    private readonly DispatcherTimer schedule = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer expiry = new();
    private readonly DispatcherTimer endLimit = new()
    {
        Interval = TimeSpan.FromSeconds(SnowSimulation.DrainMaxSeconds + SnowSimulation.FadeSeconds + 2)
    };
    private Mutex? mutex;
    private Forms.NotifyIcon? tray;
    private System.Drawing.Icon? trayIcon;
    private Forms.ToolStripMenuItem? statusItem;
    private Forms.ToolStripMenuItem? pauseItem;
    private Forms.ToolStripMenuItem? startupItem;
    private SnowSettings settings = new();
    private SettingsWindow? settingsWindow;
    private CancellationTokenSource weatherCancellation = new();
    private bool paused;
    private bool checking;
    private bool shuttingDown;
    private bool sessionLocked;
    private bool suspended;
    private DateTimeOffset nextCheck;
    private DateTimeOffset snowEnds;
    private int density;
    private string? smokePath;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var smokeIndex = Array.IndexOf(e.Args, "--smoke-test");
        if (smokeIndex >= 0)
        {
            if (smokeIndex + 1 >= e.Args.Length)
            {
                Shutdown(2);
                return;
            }
            smokePath = Path.GetFullPath(e.Args[smokeIndex + 1]);
        }
        mutex = new Mutex(true, smokePath is null ? InstanceName : InstanceName + ".Smoke", out var first);
        if (!first)
        {
            if (smokePath is null)
            {
                var command = e.Args.FirstOrDefault(arg => arg is "--preview" or "--stop" or "--exit") ?? "--settings";
                try
                {
                    using var signal = EventWaitHandle.OpenExisting(InstanceName + command);
                    signal.Set();
                }
                catch (WaitHandleCannotBeOpenedException) { }
            }
            Shutdown(smokePath is null ? 0 : 2);
            return;
        }
        if (smokePath is null && (e.Args.Contains("--exit") || e.Args.Contains("--stop")))
        {
            Shutdown();
            return;
        }
        var loadError = false;
        if (smokePath is null)
        {
            try { settings = store.Load(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
            {
                loadError = true;
            }
        }
        CreateTray();
        if (smokePath is null)
        {
            RegisterCommand("--settings", ShowSettings);
            RegisterCommand("--preview", PreviewSnow);
            RegisterCommand("--stop", StopSnow);
            RegisterCommand("--exit", () => Shutdown());
            schedule.Tick += CheckSchedule;
            nextCheck = DateTimeOffset.UtcNow.AddMinutes(settings.SnowAnyway ? settings.FrequencyMinutes : 0);
            schedule.Start();
        }
        expiry.Tick += (_, _) => EndSnow();
        endLimit.Tick += (_, _) => StopSnow();
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        SystemEvents.SessionSwitch += SessionChanged;
        SystemEvents.PowerModeChanged += PowerChanged;
        UpdateStatus();
        if (smokePath is not null)
            _ = RunSmokeTestAsync();
        else if (e.Args.Contains("--preview"))
            StartSnow(SnowRules.Preview);
        else if (loadError || e.Args.Contains("--settings") || ShowSettingsOnLaunch(e.Args))
        {
            ShowSettings();
            if (loadError)
                Notify("Snowverlay could not read its settings. Save settings to replace the invalid file.");
        }
    }

    // The Store build has no "--settings" shortcut, so a plain launch from Start opens settings.
    // Logon starts stay in the tray.
    private bool ShowSettingsOnLaunch(string[] args)
    {
        if (args.Contains("--background") || StartupRegistration.LaunchedByStartupTask())
            return false;
        return !File.Exists(store.Path) || (StartupRegistration.Packaged && args.Length == 0);
    }

    private void CreateTray()
    {
        using var iconStream = GetResourceStream(new Uri("pack://application:,,,/Assets/snowverlay.ico")).Stream;
        trayIcon = new System.Drawing.Icon(iconStream, Forms.SystemInformation.SmallIconSize);
        var menu = new Forms.ContextMenuStrip { Renderer = new BrandMenuRenderer() };
        statusItem = new Forms.ToolStripMenuItem { Enabled = false };
        menu.Items.Add(statusItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Preview snowfall (30 seconds)", null, (_, _) => Dispatch(PreviewSnow));
        menu.Items.Add("Stop snowfall", null, (_, _) => Dispatch(StopSnow));
        pauseItem = new Forms.ToolStripMenuItem("Pause automatic snowfall");
        pauseItem.Click += (_, _) => Dispatch(() =>
        {
            paused = !paused;
            pauseItem.Checked = paused;
            CancelWeather();
            if (paused)
                StopSnow();
            nextCheck = DateTimeOffset.UtcNow.AddMinutes(settings.SnowAnyway ? settings.FrequencyMinutes : 0);
            UpdateStatus();
        });
        menu.Items.Add(pauseItem);
        menu.Items.Add("Settings…", null, (_, _) => Dispatch(ShowSettings));
        startupItem = new Forms.ToolStripMenuItem("Start with Windows");
        startupItem.Click += async (_, _) =>
        {
            try
            {
                var problem = await StartupRegistration.SetEnabledAsync(!startupItem.Checked);
                if (problem is not null)
                    Notify(problem);
            }
            catch (Exception error) when (error is UnauthorizedAccessException or IOException or System.Security.SecurityException or System.Runtime.InteropServices.COMException)
            { Notify("Could not change startup settings: " + error.Message); }
            await RefreshStartupItemAsync();
        };
        menu.Items.Add(startupItem);
        menu.Opening += async (_, _) => await RefreshStartupItemAsync();
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("A punk.science product…", null, (_, _) => Brand.OpenWebsite());
        menu.Items.Add("Exit", null, (_, _) => Dispatch(() => Shutdown()));
        tray = new Forms.NotifyIcon { Icon = trayIcon, Visible = true, ContextMenuStrip = menu, Text = "Snowverlay" };
        tray.DoubleClick += (_, _) => Dispatch(ShowSettings);
    }

    private async Task RefreshStartupItemAsync()
    {
        if (startupItem is null)
            return;
        try { startupItem.Checked = await StartupRegistration.GetEnabledAsync(); }
        catch (Exception error) when (error is System.Security.SecurityException or System.Runtime.InteropServices.COMException)
        { startupItem.Enabled = false; }
    }

    private void RegisterCommand(string name, Action action)
    {
        var signal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + name);
        var wait = ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => Dispatch(action), null, Timeout.Infinite, false);
        commands.Add((signal, wait));
    }

    private void Dispatch(Action action)
    {
        if (!shuttingDown)
            Dispatcher.BeginInvoke(action);
    }

    private void ShowSettings()
    {
        StopSnow();
        if (settingsWindow is not null)
        {
            settingsWindow.Activate();
            return;
        }
        settingsWindow = new SettingsWindow(settings, candidate =>
        {
            store.Save(candidate);
            settings = candidate;
            CancelWeather();
            nextCheck = DateTimeOffset.UtcNow.AddMinutes(settings.SnowAnyway ? settings.FrequencyMinutes : 0);
            UpdateStatus();
        });
        settingsWindow.Closed += (_, _) => settingsWindow = null;
        settingsWindow.Show();
    }

    private async void CheckSchedule(object? sender, EventArgs e)
    {
        if (paused || sessionLocked || suspended || checking || settingsWindow is not null || DateTimeOffset.UtcNow < nextCheck)
            return;
        nextCheck = DateTimeOffset.UtcNow.AddMinutes(settings.FrequencyMinutes);
        if (settings.Probability == 0 || (!settings.SnowAnyway && !settings.CanCheckWeather))
            return;
        var candidate = settings;
        var token = weatherCancellation.Token;
        checking = true;
        try
        {
            if (!candidate.SnowAnyway)
            {
                var temperature = await new WeatherClient(http).GetTemperatureAsync(candidate, token);
                if (token.IsCancellationRequested)
                    return;
                if (!SnowRules.IsCold(temperature))
                {
                    UpdateStatus($"{temperature:0.#} °C · waiting for colder weather");
                    return;
                }
            }
            if (token.IsCancellationRequested || paused || sessionLocked || suspended || settingsWindow is not null || overlays.Count > 0)
                return;
            var snowfall = SnowRules.Roll(candidate.Probability, Random.Shared.NextDouble);
            if (snowfall is not null)
                StartSnow(snowfall);
            else
                UpdateStatus("No snow this time · waiting for next check");
        }
        catch (OperationCanceledException)
        {
            if (!token.IsCancellationRequested)
                UpdateStatus("Weather timed out · retrying next interval");
        }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            UpdateStatus("Weather unavailable · retrying next interval");
        }
        finally { checking = false; }
    }

    private void PreviewSnow()
    {
        settingsWindow?.Close();
        StartSnow(SnowRules.Preview);
    }

    private void StartSnow(SnowEvent snowfall)
    {
        StopSnow();
        if (settingsWindow is not null || sessionLocked || suspended)
            return;
        density = snowfall.Density;
        snowEnds = DateTimeOffset.UtcNow.AddSeconds(snowfall.DurationSeconds);
        foreach (var screen in Forms.Screen.AllScreens)
        {
            var overlay = new OverlayWindow(screen, density);
            overlay.Surface.Ended += (_, _) => Dispatch(StopSnowIfEnded);
            overlays.Add(overlay);
            overlay.Show();
        }
        expiry.Interval = TimeSpan.FromSeconds(snowfall.DurationSeconds);
        expiry.Start();
        UpdateStatus("Snowing · " + overlays.Count + " monitor(s)");
    }

    // Ends a snowfall that has run its time: falling flakes land, then each screen fades out.
    private void EndSnow()
    {
        expiry.Stop();
        foreach (var overlay in overlays)
            overlay.Surface.End();
        endLimit.Start();
        StopSnowIfEnded();
    }

    private void StopSnowIfEnded()
    {
        if (endLimit.IsEnabled && overlays.All(overlay => overlay.Surface.Finished))
            StopSnow();
    }

    private void StopSnow()
    {
        expiry.Stop();
        endLimit.Stop();
        foreach (var overlay in overlays)
            overlay.Close();
        overlays.Clear();
        UpdateStatus();
    }

    private void DisplayChanged(object? sender, EventArgs e) => Dispatch(() =>
    {
        var remaining = (int)Math.Ceiling((snowEnds - DateTimeOffset.UtcNow).TotalSeconds);
        if (overlays.Count > 0 && remaining > 0)
            StartSnow(new SnowEvent(remaining, density));
        else
            StopSnow();
    });

    private void SessionChanged(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock)
            Dispatch(() => { sessionLocked = true; CancelWeather(); StopSnow(); });
        else if (e.Reason == SessionSwitchReason.SessionUnlock)
            Dispatch(() => { sessionLocked = false; nextCheck = DateTimeOffset.UtcNow.AddMinutes(settings.FrequencyMinutes); });
    }

    private void PowerChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend)
            Dispatch(() => { suspended = true; CancelWeather(); StopSnow(); });
        else if (e.Mode == PowerModes.Resume)
            Dispatch(() => { suspended = false; nextCheck = DateTimeOffset.UtcNow.AddMinutes(settings.FrequencyMinutes); });
    }

    private void CancelWeather()
    {
        weatherCancellation.Cancel();
        weatherCancellation.Dispose();
        weatherCancellation = new CancellationTokenSource();
    }

    private void UpdateStatus(string? message = null)
    {
        var status = paused ? "Automatic snowfall paused"
            : message ?? (settings.Probability == 0 ? "Automatic snow chance: 0%"
            : settings.SnowAnyway ? "Snow anyway · waiting for next roll"
            : settings.CanCheckWeather ? "Weather mode · waiting for next check" : "Set a location or enable Snow anyway");
        if (statusItem is not null)
            statusItem.Text = status;
        if (tray is not null)
            tray.Text = ("Snowverlay · " + status)[..Math.Min(63, 10 + status.Length)];
    }

    private void Notify(string text)
    {
        if (tray is not null)
        {
            tray.BalloonTipTitle = "Snowverlay";
            tray.BalloonTipText = text;
            tray.ShowBalloonTip(5000);
        }
    }

    private async Task RunSmokeTestAsync()
    {
        try
        {
            var foreground = NativeWindows.GetForegroundWindow();
            StartSnow(new SnowEvent(10, 2));
            await Task.Delay(1500);
            var windows = overlays.Select(overlay =>
            {
                var styles = NativeWindows.GetWindowLong(overlay.Handle, NativeWindows.ExtendedStyle);
                NativeWindows.GetWindowRect(overlay.Handle, out var bounds);
                var expected = overlay.Screen.Bounds;
                return new
                {
                    monitor = overlay.Screen.DeviceName,
                    clickThrough = (styles & NativeWindows.RequiredStyles) == NativeWindows.RequiredStyles,
                    boundsMatch = bounds.Left == expected.Left && bounds.Top == expected.Top
                        && bounds.Right == expected.Right && bounds.Bottom == expected.Bottom,
                    frames = overlay.Surface.FrameCount
                };
            }).ToArray();
            var passed = windows.Length == Forms.Screen.AllScreens.Length && windows.Length > 0
                && windows.All(window => window.clickThrough && window.boundsMatch && window.frames > 0)
                && NativeWindows.GetForegroundWindow() == foreground && tray?.Visible == true;
            // A snowfall that runs its time lets flakes land and fades out before the end limit.
            var windDown = System.Diagnostics.Stopwatch.StartNew();
            EndSnow();
            var keptForWindDown = overlays.Count > 0;
            while (overlays.Count > 0 && windDown.Elapsed < endLimit.Interval + TimeSpan.FromSeconds(1))
                await Task.Delay(100);
            var endsGracefully = keptForWindDown && overlays.Count == 0 && windDown.Elapsed < endLimit.Interval;
            StartSnow(new SnowEvent(10, 2));
            StopSnow();
            var stopped = overlays.Count == 0 && !expiry.IsEnabled && !endLimit.IsEnabled;
            settings = new SnowSettings { SnowAnyway = true, Probability = 100 };
            nextCheck = DateTimeOffset.UtcNow.AddSeconds(-1);
            CheckSchedule(this, EventArgs.Empty);
            var automaticSnow = overlays.Count > 0;
            paused = true;
            StopSnow();
            nextCheck = DateTimeOffset.UtcNow.AddSeconds(-1);
            CheckSchedule(this, EventArgs.Empty);
            var pauseWorks = overlays.Count == 0;
            var settingsTest = new SettingsWindow(new SnowSettings(), _ => { });
            settingsTest.Show();
            await Task.Delay(200);
            var settingsShown = settingsTest.IsVisible;
            var dpi = VisualTreeHelper.GetDpi(settingsTest);
            var bitmap = new RenderTargetBitmap((int)(settingsTest.ActualWidth * dpi.DpiScaleX),
                (int)(settingsTest.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            bitmap.Render(settingsTest);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var image = File.Create(smokePath + ".png"))
                encoder.Save(image);
            settingsTest.Close();
            // Reads the Run key, or the startup task in the Store build; a failure throws.
            var startWithWindows = await StartupRegistration.GetEnabledAsync();
            var allPassed = passed && endsGracefully && stopped && settingsShown && automaticSnow && pauseWorks;
            File.WriteAllText(smokePath!, JsonSerializer.Serialize(new { passed = allPassed, endsGracefully, windDownSeconds = windDown.Elapsed.TotalSeconds, stopped, settingsShown, automaticSnow, pauseWorks, packaged = StartupRegistration.Packaged, startWithWindows, windows }));
            Shutdown(allPassed ? 0 : 1);
        }
        catch (Exception error)
        {
            File.WriteAllText(smokePath!, JsonSerializer.Serialize(new { passed = false, error = error.ToString() }));
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        shuttingDown = true;
        schedule.Stop();
        StopSnow();
        settingsWindow?.Close();
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        SystemEvents.SessionSwitch -= SessionChanged;
        SystemEvents.PowerModeChanged -= PowerChanged;
        foreach (var (signal, wait) in commands)
        {
            wait.Unregister(null);
            signal.Dispose();
        }
        tray?.Dispose();
        trayIcon?.Dispose();
        weatherCancellation.Cancel();
        weatherCancellation.Dispose();
        http.Dispose();
        mutex?.Dispose();
        base.OnExit(e);
    }
}
