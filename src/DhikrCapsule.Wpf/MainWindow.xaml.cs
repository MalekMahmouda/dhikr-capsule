using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Windows.Threading;
using DhikrCapsule.Core;
using DhikrCapsule.Wpf.Models;
using DhikrCapsule.Wpf.Services;
using DhikrCapsule.Wpf.Views;

namespace DhikrCapsule.Wpf;

public partial class MainWindow : Window
{
    private enum CapsuleState { Calm, Alert, Angry }
    private sealed record PrayerRow(string Name, string Label, string TimeText, DateTime Time, bool IsNext = false);
    private sealed record PendingPrompt(DateTime Due, string Prayer, string Key, int Attempt);

    private readonly ObservableCollection<PrayerRow> _prayerRows = new();
    private readonly HashSet<string> _seenCheckIns = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _attempts = new(StringComparer.Ordinal);
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _blinkTimer = new() { Interval = TimeSpan.FromMilliseconds(3600) };
    private readonly TranslateTransform _shakeTransform = new();
    private WidgetSettings _settings = new();
    private List<PrayerTime> _today = new();
    private PrayerTime? _nextPrayer;
    private PendingPrompt? _pendingPrompt;
    private DateTime _currentDate;
    private DateTime _angryUntil = DateTime.MinValue;
    private bool _dialogOpen;
    private bool _isExpanded;
    private bool _isLoaded;
    private bool _updateCheckRunning;
    private bool _updateInstalling;
    private const double DockPeekPixels = 6;
    private bool _dockHidden;
    private readonly DispatcherTimer _dockHideTimer = new() { Interval = TimeSpan.FromSeconds(20) };
    private readonly DispatcherTimer _desktopSinkTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly DispatcherTimer _dhikrTimer = new() { Interval = TimeSpan.FromMinutes(8) };
    private bool _pinnedExpanded;
    private bool _userPositioned;
    private bool _dragPending;
    private bool _dragged;
    private System.Windows.Point _dragStart;
    private int _bubbleToken;
    private bool _bubbleIsNag;
    private string? _nagKey;
    private string _nagPrayer = string.Empty;
    private int _nagAttempt;
    private string _markedNext = string.Empty;
    private HashSet<string> _prayerLog = new(StringComparer.Ordinal);
    private DateTime _lastTick = DateTime.MinValue;
    private DateTime _lastUpdateCheck = DateTime.MinValue;
    private UpdateInfo? _availableUpdate;
    private CapsuleState _state = CapsuleState.Calm;
    private string _stateHint = string.Empty;
    private static readonly Random BlinkRandom = new();

    public MainWindow()
    {
        InitializeComponent();
        PrayerTimesItems.ItemsSource = _prayerRows;
        CapsuleFrame.RenderTransform = _shakeTransform;
        _clockTimer.Tick += ClockTimer_Tick;
        _blinkTimer.Tick += (_, _) => { if (_state == CapsuleState.Calm) Blink(); };
        _blinkTimer.Start();
        _dockHideTimer.Tick += (_, _) =>
        {
            if (IsDockMode && !_dockHidden && !_isExpanded && !_dialogOpen && !IsMouseOver)
                HideDock(animate: true);
        };
        _dhikrTimer.Tick += (_, _) =>
        {
            // The crescent speaks up every few minutes with a short dhikr line.
            if (_state == CapsuleState.Calm && !_isExpanded && !_dialogOpen && !_bubbleIsNag)
                ShowBubble(PickDhikrLine(), seconds: 6, isNag: false);
        };
        _desktopSinkTimer.Tick += (_, _) =>
        {
            // Newly opened windows pass above the capsule; keep it settled on the desktop
            // unless the user is interacting with it right now.
            if (IsDesktopMode && !_isExpanded && !_dialogOpen && !IsMouseOver)
                SinkToDesktop(new WindowInteropHelper(this).EnsureHandle());
        };
        StateChanged += (_, _) =>
        {
            // Win+D minimizes every window; the capsule belongs to the desktop, so it stays.
            if (WindowState == WindowState.Minimized && IsDesktopMode)
                WindowState = WindowState.Normal;
        };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _settings = SettingsStore.Load();
        _isLoaded = true;
        CapsuleLog.Write($"startup v{UpdateChecker.CurrentVersion()} mode={DisplayModes.Normalize(_settings.DisplayMode)} os={Environment.OSVersion.Version}");
        ApplyLocalization();
        ApplyDisplayMode();
        RefreshPrayerData(DateTime.Now, markPastCheckIns: true);
        UpdateClockAndPrayer(DateTime.Now);
        BuildContextMenu();
        _prayerLog = PrayerLogStore.Load();
        RefreshStreak();
        _clockTimer.Start();
        StartMascotLife();
        if (!_settings.Welcomed)
        {
            // First run: a short welcome instead of silence, shown once ever.
            _settings.Welcomed = true;
            SettingsStore.Save(_settings);
            ShowBubble(_settings.Language == "ar" ? "أهلًا بك في كبسولة الذكر 🌙" : "Welcome to Dhikr Capsule 🌙", 9, isNag: false);
            var hello = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            hello.Tick += (_, _) =>
            {
                hello.Stop();
                ShowBubble(_settings.Language == "ar"
                    ? "مرّر أو انقر لعرض المواقيت · زرّ أيمن للقائمة"
                    : "Hover or click for prayer times · right-click for the menu", 9, isNag: false);
            };
            hello.Start();
        }

        // One quiet update check shortly after launch; a daily recheck runs from the clock timer.
        var startupCheck = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        startupCheck.Tick += async (_, _) =>
        {
            startupCheck.Stop();
            await CheckForUpdatesAsync(userInitiated: false);
        };
        startupCheck.Start();
    }

    private void ClockTimer_Tick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        if (_lastTick != DateTime.MinValue && _settings.SoundAtPrayer)
        {
            foreach (var prayer in _today)
            {
                if (_lastTick < prayer.LocalTime && now >= prayer.LocalTime && _settings.AlertsEnabledFor(prayer.Name))
                {
                    System.Media.SystemSounds.Asterisk.Play();
                    ShowBubble(_settings.Language == "ar"
                        ? $"حان الآن وقت صلاة {PrayerLabel(prayer.Name)} 🕌"
                        : $"{PrayerLabel(prayer.Name)} time has arrived 🕌", 12, isNag: false);
                    break;
                }
            }
        }
        _lastTick = now;
        if (now.Date != _currentDate)
            RefreshPrayerData(now, markPastCheckIns: false);

        UpdateClockAndPrayer(now);

        if (_settings.AutoCheckUpdates && !_updateCheckRunning && now - _lastUpdateCheck > TimeSpan.FromHours(24))
            _ = CheckForUpdatesAsync(userInitiated: false);

        if (_dialogOpen) return;

        if (_pendingPrompt is { } pending && now >= pending.Due)
        {
            _pendingPrompt = null;
            ShowPrayerPrompt(pending.Prayer, pending.Key, pending.Attempt);
            return;
        }

        foreach (var prayer in _today)
        {
            var key = CheckInKey(now.Date, prayer.Name);
            if (_seenCheckIns.Contains(key) || now < prayer.LocalTime.AddMinutes(20)) continue;
            _seenCheckIns.Add(key);
            if (_settings.AlertsEnabledFor(prayer.Name))
                ShowPrayerPrompt(prayer.Name, key, _attempts.GetValueOrDefault(key) + 1);
            break;
        }

        if (_state == CapsuleState.Angry && now >= _angryUntil)
        {
            if (_nagKey is not null && _nagAttempt < 3)
            {
                // Still no "prayed": come back louder in a few minutes (three check-ins at most).
                _pendingPrompt = new PendingPrompt(now.AddMinutes(8), _nagPrayer, _nagKey, _nagAttempt + 1);
            }
            else
            {
                _nagKey = null;
            }
            _stateHint = string.Empty;
            ApplyState(IsNextPrayerSoon(now) ? CapsuleState.Alert : CapsuleState.Calm, shake: false);
        }
    }

    private void RefreshPrayerData(DateTime now, bool markPastCheckIns)
    {
        _currentDate = now.Date;
        _today = PrayerTimesEngine.Calculate(now.Date, _settings.Latitude, _settings.Longitude, TimeZoneInfo.Local).ToList();
        _prayerRows.Clear();
        var sunrise = PrayerTimesEngine.CalculateSunrise(now.Date, _settings.Latitude, _settings.Longitude, TimeZoneInfo.Local);
        foreach (var prayer in _today)
        {
            _prayerRows.Add(new PrayerRow(prayer.Name, PrayerLabel(prayer.Name), FormatTime(prayer.LocalTime), prayer.LocalTime));
            if (prayer.Name == "Fajr")
                _prayerRows.Add(new PrayerRow("Sunrise", PrayerLabel("Sunrise"), FormatTime(sunrise), sunrise));
        }

        // Check-in state is per day; drop keys from earlier dates so the sets stay small.
        var todayPrefix = $"{now.Date:yyyy-MM-dd}:";
        _seenCheckIns.RemoveWhere(key => !key.StartsWith(todayPrefix, StringComparison.Ordinal));
        foreach (var stale in _attempts.Keys.Where(key => !key.StartsWith(todayPrefix, StringComparison.Ordinal)).ToList())
            _attempts.Remove(stale);

        if (markPastCheckIns)
        {
            foreach (var prayer in _today.Where(p => now >= p.LocalTime.AddMinutes(20)))
                _seenCheckIns.Add(CheckInKey(now.Date, prayer.Name));
        }
    }

    private void UpdateClockAndPrayer(DateTime now)
    {
        CurrentTimeText.Text = FormatClock(now);
        DateText.Text = FormatDate(now);
        var upcoming = _today.FirstOrDefault(p => p.LocalTime > now);
        if (upcoming is null)
        {
            var tomorrow = now.Date.AddDays(1);
            upcoming = PrayerTimesEngine.Calculate(tomorrow, _settings.Latitude, _settings.Longitude, TimeZoneInfo.Local)[0];
        }
        _nextPrayer = upcoming;
        if (_markedNext != upcoming.Name)
        {
            _markedNext = upcoming.Name;
            for (var i = 0; i < _prayerRows.Count; i++)
            {
                var row = _prayerRows[i];
                var wanted = row.Name == upcoming.Name;
                if (row.IsNext != wanted) _prayerRows[i] = row with { IsNext = wanted };
            }
        }
        NextPrayerText.Text = PrayerLabel(upcoming.Name);
        NextPrayerLabel.Text = _settings.Language == "ar" ? "الصلاة القادمة" : $"NEXT PRAYER · {upcoming.Name.ToUpperInvariant()}";
        var remaining = upcoming.LocalTime - now;
        CountdownText.Text = remaining.TotalMinutes < 1
            ? (_settings.Language == "ar" ? "الآن" : "now")
            : (_settings.Language == "ar"
                ? $"بعد {Math.Max(0, (int)remaining.TotalHours):00}:{remaining.Minutes:00}"
                : $"in {Math.Max(0, (int)remaining.TotalHours):00}:{remaining.Minutes:00}");

        if (_state != CapsuleState.Angry)
            ApplyState(IsNextPrayerSoon(now) ? CapsuleState.Alert : CapsuleState.Calm, shake: false);
    }

    private bool IsNextPrayerSoon(DateTime now) =>
        _nextPrayer is not null && _nextPrayer.LocalTime > now
        && (_nextPrayer.LocalTime - now) <= TimeSpan.FromMinutes(Math.Clamp(_settings.NotifyBeforeMinutes, 5, 60));

    private void ApplyLocalization()
    {
        var arabic = _settings.Language == "ar";
        CapsuleGrid.FlowDirection = arabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        SettingsButton.Content = arabic ? "الإعدادات" : "Settings";
        SnoozeButton.Content = arabic ? "تأجيل ١٠ د" : "Snooze 10m";
        ExitButton.Content = "×";
        ExitButton.ToolTip = arabic ? "إغلاق كبسولة الذكر" : "Exit Dhikr Capsule";
        LocationText.Text = _settings.City;
        MethodText.Text = arabic ? "أم القرى · العصر شافعي" : "Umm al-Qura · Shafi'i Asr";
        RefreshQibla();
        RefreshStreak();
        for (var i = 0; i < _prayerRows.Count; i++)
        {
            var row = _prayerRows[i];
            _prayerRows[i] = row with { Label = PrayerLabel(row.Name), TimeText = FormatTime(row.Time) };
        }
        PrayerTimesItems.Items.Refresh();
        if (_availableUpdate is not null) RefreshUpdateBar();
    }

    private string PrayerLabel(string name)
    {
        if (_settings.Language != "ar") return name;
        return name switch
        {
            "Fajr" => "الفجر", "Dhuhr" => "الظهر", "Asr" => "العصر",
            "Maghrib" => "المغرب", "Isha" => "العشاء", "Sunrise" => "الشروق", _ => name,
        };
    }

    private string FormatClock(DateTime time) =>
        _settings.Clock24Hours ? time.ToString("HH:mm", CultureInfo.InvariantCulture) : FormatTime(time);

    private string FormatDate(DateTime date) =>
        _settings.Language == "ar"
            ? date.ToString("dddd d MMMM", new CultureInfo("ar-EG"))
            : date.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);

    private string FormatTime(DateTime time)
    {
        if (_settings.Clock24Hours)
            return time.ToString("HH:mm", CultureInfo.InvariantCulture);
        var text = time.ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant();
        return _settings.Language == "ar" ? text.Replace("am", "ص").Replace("pm", "م") : text;
    }
    private static string CheckInKey(DateTime date, string prayer) => $"{date:yyyy-MM-dd}:{prayer}";

    private void ApplyState(CapsuleState state, bool shake)
    {
        _state = state;
        switch (state)
        {
            case CapsuleState.Calm:
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(245, 178, 95));
                EyeLeft.Width = EyeRight.Width = 4.6;
                EyeLeft.Height = EyeRight.Height = 7.5;
                EyeLeft.Fill = EyeRight.Fill = new SolidColorBrush(Color.FromRgb(255, 244, 217));
                LeftBrow.Visibility = RightBrow.Visibility = Visibility.Collapsed;
                StateHintText.Text = _stateHint;
                StateHintText.Visibility = string.IsNullOrWhiteSpace(_stateHint) ? Visibility.Collapsed : Visibility.Visible;
                if (_bubbleIsNag) HideBubble();
                break;
            case CapsuleState.Alert:
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(245, 166, 35));
                EyeLeft.Width = EyeRight.Width = 5.6;
                EyeLeft.Height = EyeRight.Height = 10.5;
                EyeLeft.Fill = EyeRight.Fill = new SolidColorBrush(Color.FromRgb(255, 231, 166));
                LeftBrow.Visibility = RightBrow.Visibility = Visibility.Collapsed;
                StateHintText.Text = _settings.Language == "ar" ? "الصلاة قريبة · انتباه" : "PRAYER SOON · EYES OPEN";
                StateHintText.Visibility = Visibility.Visible;
                if (IsDockMode && _dockHidden)
                {
                    RevealDock(animate: true);
                    _dockHideTimer.Stop();
                    _dockHideTimer.Start();
                }
                break;
            case CapsuleState.Angry:
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(255, 112, 67));
                EyeLeft.Width = EyeRight.Width = 5.0;
                EyeLeft.Height = EyeRight.Height = 7.0;
                EyeLeft.Fill = EyeRight.Fill = new SolidColorBrush(Color.FromRgb(255, 180, 112));
                LeftBrow.Visibility = RightBrow.Visibility = Visibility.Visible;
                StateHintText.Text = _settings.Language == "ar" ? "تم التأجيل · سأذكّرك بلطف" : "SNOOZED · I’LL CHECK BACK GENTLY";
                StateHintText.Visibility = Visibility.Visible;
                if (shake) ShakeCapsule();
                ShowBubble(_settings.Language == "ar" ? "ما زلت لم تصلِّ! 🕌" : "Still waiting on your prayer! 🕌", seconds: 0, isNag: true);
                break;
        }
    }

    private void Blink()
    {
        if (!MotionAllowed) return;
        if (BlinkRandom.Next(100) < 42) return;
        var close = new DoubleAnimation(0.12, TimeSpan.FromMilliseconds(95)) { AutoReverse = true };
        LeftEyeScale.BeginAnimation(ScaleTransform.ScaleYProperty, close);
        RightEyeScale.BeginAnimation(ScaleTransform.ScaleYProperty, close.Clone());
    }

    private void ShakeCapsule()
    {
        if (!MotionAllowed) return;
        var shake = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(620) };
        shake.KeyFrames.Add(new EasingDoubleKeyFrame(-5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(90))));
        shake.KeyFrames.Add(new EasingDoubleKeyFrame(5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200))));
        shake.KeyFrames.Add(new EasingDoubleKeyFrame(-3, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(310))));
        shake.KeyFrames.Add(new EasingDoubleKeyFrame(3, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(420))));
        shake.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(620))));
        _shakeTransform.BeginAnimation(TranslateTransform.XProperty, shake);
    }

    private void Window_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isLoaded || _isExpanded) return;
        ExpandCapsule();
    }

    private void Window_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        EyesShift.X = 0;
        EyesShift.Y = 0;
        if (!_isLoaded || !_isExpanded || _dialogOpen || _pinnedExpanded) return;
        CollapseCapsule();
    }

    private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Press starts a possible drag (dock mode owns its spot, so no drag there);
        // a release without movement is the click that pins the capsule open.
        _dragged = false;
        if (!IsDockMode)
        {
            _dragPending = true;
            _dragStart = e.GetPosition(this);
        }
    }

    private void Window_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _dragPending = false;
        if (_dragged)
        {
            _dragged = false;
            return;
        }
        // Click pins the capsule open (tap-friendly); click again to let it collapse.
        _pinnedExpanded = !_pinnedExpanded;
        if (_pinnedExpanded && !_isExpanded) ExpandCapsule();
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_dragPending)
        {
            if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
            {
                _dragPending = false;
            }
            else
            {
                var fromStart = e.GetPosition(this) - _dragStart;
                if (Math.Abs(fromStart.X) > 5 || Math.Abs(fromStart.Y) > 5)
                {
                    _dragPending = false;
                    _dragged = true;
                    try { DragMove(); } catch { /* DragMove only works while the button is held. */ }
                    _userPositioned = true;
                    SaveCapsulePosition();
                }
            }
        }
        // The eyes follow the cursor: the crescent gently watches back.
        var pos = e.GetPosition(EyesLayer);
        EyesShift.X = Math.Clamp((pos.X - 33.5) / 14.0, -1.8, 1.8);
        EyesShift.Y = Math.Clamp((pos.Y - 32.0) / 16.0, -1.5, 1.5);
    }

    private void ExpandCapsule()
    {
        if (IsDockMode && _dockHidden) RevealDock(animate: true);
        _isExpanded = true;
        ExpandedPanel.Visibility = Visibility.Visible;
        ExpandedPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190)));
        AnimateWindow(expanded: true);
    }

    private void CollapseCapsule()
    {
        _isExpanded = false;
        ExpandedPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(120)));
        AnimateWindow(expanded: false);
        if (IsDockMode) HideDock(animate: true);
    }

    private bool MotionAllowed => !_settings.ReduceMotion && ClientAreaAnimationEnabled;

    private static bool ClientAreaAnimationEnabled
    {
        get
        {
            try
            {
                const uint SpiGetClientAreaAnimation = 0x1042;
                SystemParametersInfo(SpiGetClientAreaAnimation, 0, out bool enabled, 0);
                return enabled;
            }
            catch { return true; }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SystemParametersInfo(uint action, uint param, out bool value, uint winIni);

    private void RefreshStreak()
    {
        var streak = PrayerLogStore.CurrentStreak(_prayerLog, DateTime.Today);
        StreakText.Text = streak <= 0
            ? string.Empty
            : _settings.Language == "ar" ? $"🔥 سلسلة {streak} يوم" : $"🔥 {streak}-day streak";
        StreakText.Visibility = streak <= 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RefreshQibla()
    {
        var bearing = Qibla.BearingFrom(_settings.Latitude, _settings.Longitude);
        QiblaArrow.RenderTransform = new RotateTransform(Math.Round(bearing));
        QiblaText.Text = _settings.Language == "ar"
            ? $"القبلة {Math.Round(bearing)}°"
            : $"Qibla {Math.Round(bearing)}°";
    }

    private void StartMascotLife()
    {
        if (MotionAllowed)
        {
            var bob = new DoubleAnimation(0, -2.6, TimeSpan.FromSeconds(1.9))
            {
                AutoReverse = true,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            MascotBob.BeginAnimation(TranslateTransform.YProperty, bob);
        }
        _dhikrTimer.Start();
    }

    private static readonly (string Ar, string En)[] DhikrLines =
    {
        ("سبحان الله وبحمده", "SubhanAllah wa bihamdihi"),
        ("الحمد لله", "Alhamdulillah"),
        ("لا إله إلا الله", "La ilaha illa Allah"),
        ("الله أكبر", "Allahu akbar"),
        ("أستغفر الله", "Astaghfirullah"),
        ("لا حول ولا قوة إلا بالله", "La hawla wa la quwwata illa billah"),
        ("اللهم صلِّ على محمد", "Allahumma salli ala Muhammad"),
        ("سبحان الله والحمد لله", "SubhanAllah walhamdulillah"),
    };

    private string PickDhikrLine()
    {
        var line = DhikrLines[BlinkRandom.Next(DhikrLines.Length)];
        return _settings.Language == "ar" ? line.Ar : line.En;
    }

    private void ShowBubble(string text, int seconds, bool isNag)
    {
        var token = ++_bubbleToken;
        _bubbleIsNag = isNag;
        DhikrBubbleText.Text = text;
        DhikrBubble.Visibility = Visibility.Visible;
        DhikrBubble.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)));
        if (seconds <= 0) return; // a nag bubble stays until the state changes
        var hide = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        hide.Tick += (_, _) =>
        {
            hide.Stop();
            if (token == _bubbleToken) HideBubble();
        };
        hide.Start();
    }

    private void HideBubble()
    {
        _bubbleToken++;
        _bubbleIsNag = false;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(280));
        fade.Completed += (_, _) => { if (!_bubbleIsNag) DhikrBubble.Visibility = Visibility.Collapsed; };
        DhikrBubble.BeginAnimation(OpacityProperty, fade);
    }

    private void AnimateWindow(bool expanded)
    {
        var work = SystemParameters.WorkArea;
        var width = expanded ? ExpandedWidth : CollapsedWidth;
        var height = expanded ? ExpandedHeight : CollapsedHeight;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(WidthProperty, new DoubleAnimation(width, TimeSpan.FromMilliseconds(210)) { EasingFunction = ease });
        BeginAnimation(HeightProperty, new DoubleAnimation(height, TimeSpan.FromMilliseconds(230)) { EasingFunction = ease });
        if (expanded)
        {
            // The full panel always sits fully on screen: centered, clamped to the work area.
            var centered = work.Left + Math.Max(0, (work.Width - width) / 2.0);
            var target = Math.Clamp(centered, work.Left, Math.Max(work.Left, work.Right - width));
            BeginAnimation(Window.LeftProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(210)) { EasingFunction = ease });
            var topTarget = Math.Clamp(Top, work.Top, Math.Max(work.Top, work.Bottom - height));
            BeginAnimation(Window.TopProperty, new DoubleAnimation(topTarget, TimeSpan.FromMilliseconds(230)) { EasingFunction = ease });
        }
        else if (_userPositioned)
        {
            // Keep the spot the user dragged the island to, fully on screen.
            BeginAnimation(Window.LeftProperty, null);
            BeginAnimation(Window.TopProperty, null);
            Left = Math.Clamp(Left, work.Left, Math.Max(work.Left, work.Right - CollapsedWidth));
            Top = Math.Clamp(Top, work.Top, Math.Max(work.Top, work.Bottom - CollapsedHeight));
        }
        else
        {
            var left = work.Left + (work.Width - width) / 2.0;
            BeginAnimation(Window.LeftProperty, new DoubleAnimation(left, TimeSpan.FromMilliseconds(210)) { EasingFunction = ease });
        }
        if (!expanded)
        {
            var hide = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            hide.Tick += (_, _) => { hide.Stop(); if (!_isExpanded) ExpandedPanel.Visibility = Visibility.Collapsed; };
            hide.Start();
        }
    }

    private bool IsDockMode => DisplayModes.Normalize(_settings.DisplayMode) == DisplayModes.Dock;

    private void ApplyDisplayMode()
    {
        var mode = DisplayModes.Normalize(_settings.DisplayMode);
        try
        {
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        switch (mode)
        {
            case DisplayModes.Desktop:
                // Default: the capsule sits at the bottom of the window stack, so it shows
                // exactly when the desktop shows. (The window is transparent/layered, which
                // Windows does not allow to be re-parented to the desktop layer, so z-order
                // sinking is used instead; the timer and Win+D restore keep it there.)
                _dockHideTimer.Stop();
                _dockHidden = false;
                Topmost = false;
                // No immediate sink: on launch the capsule first shows like any new window
                // (so "it opened" is visible), then the timer settles it onto the desktop.
                _desktopSinkTimer.Start();
                PositionInitial();
                break;
            case DisplayModes.Dock:
                // Dock: rest hidden at the top edge with a thin sliver showing.
                _desktopSinkTimer.Stop();
                Topmost = true;
                PositionAtTopCenter(Width);
                HideDock(animate: false);
                break;
            default:
                // Legacy: floats above all windows.
                _desktopSinkTimer.Stop();
                _dockHideTimer.Stop();
                _dockHidden = false;
                Topmost = true;
                PositionInitial();
                break;
        }
        CapsuleLog.Write($"display mode applied: {mode}");
        }
        catch (Exception error)
        {
            // Placement must never take the capsule down; the legacy topmost layout always works.
            CapsuleLog.Write($"display mode '{mode}' failed, falling back to topmost", error);
            _dockHideTimer.Stop();
            _dockHidden = false;
            Topmost = true;
            PositionAtTopCenter(Width);
        }
    }

    private void RevealDock(bool animate)
    {
        _dockHidden = false;
        _dockHideTimer.Stop();
        var top = SystemParameters.WorkArea.Top + FloatingTopMargin;
        if (animate)
            BeginAnimation(TopProperty, new DoubleAnimation(top, TimeSpan.FromMilliseconds(230)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        else
            Top = top;
    }

    private void HideDock(bool animate)
    {
        _dockHidden = true;
        // Hide against the collapsed height so a concurrent collapse animation still ends on a 6 px sliver.
        var top = SystemParameters.WorkArea.Top + FloatingTopMargin - (CollapsedHeight - DockPeekPixels);
        if (animate)
            BeginAnimation(TopProperty, new DoubleAnimation(top, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
        else
            Top = top;
    }

    private bool IsDesktopMode => DisplayModes.Normalize(_settings.DisplayMode) == DisplayModes.Desktop;

    private static void SinkToDesktop(IntPtr hwnd) =>
        SetWindowPos(hwnd, HwndBottom, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);

    private const double FloatingTopMargin = 0;
    private const double CollapsedWidth = 264.0;
    private const double CollapsedHeight = 24.0;
    private const double ExpandedWidth = 560.0;
    private const double ExpandedHeight = 230.0;

    private void PositionAtTopCenter(double width)
    {
        // The pill floats just below the top edge instead of clamping to it.
        var work = SystemParameters.WorkArea;
        Left = work.Left + (work.Width - width) / 2.0;
        Top = work.Top + FloatingTopMargin;
    }

    private void PositionInitial()
    {
        var work = SystemParameters.WorkArea;
        if (_settings.PositionLeft is double savedLeft && _settings.PositionTop is double savedTop
            && savedLeft >= work.Left && savedLeft <= work.Right - CollapsedWidth
            && savedTop >= work.Top && savedTop <= work.Bottom - CollapsedHeight)
        {
            BeginAnimation(Window.LeftProperty, null);
            BeginAnimation(Window.TopProperty, null);
            Left = savedLeft;
            Top = savedTop;
            _userPositioned = true;
            CapsuleLog.Write($"capsule position restored: {savedLeft:0},{savedTop:0}");
        }
        else
        {
            PositionAtTopCenter(Width);
        }
    }

    private void SaveCapsulePosition()
    {
        var work = SystemParameters.WorkArea;
        Left = Math.Clamp(Left, work.Left, Math.Max(work.Left, work.Right - CollapsedWidth));
        Top = Math.Clamp(Top, work.Top, Math.Max(work.Top, work.Bottom - CollapsedHeight));
        _settings.PositionLeft = Left;
        _settings.PositionTop = Top;
        SettingsStore.Save(_settings);
        CapsuleLog.Write($"capsule position saved: {Left:0},{Top:0}");
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _dialogOpen = true;
        try
        {
            var dialog = new SettingsWindow(_settings) { Owner = this };
            if (dialog.ShowDialog() == true && dialog.UpdatedSettings is { } updated)
            {
                _settings = updated;
                SettingsStore.Save(_settings);
                ThemeService.Apply(updated.Theme);
                ApplyLocalization();
                RefreshPrayerData(DateTime.Now, markPastCheckIns: false);
                UpdateClockAndPrayer(DateTime.Now);
                ApplyDisplayMode();
            }
        }
        finally { _dialogOpen = false; }
    }

    private void SnoozeButton_Click(object sender, RoutedEventArgs e) => QueueSnooze();

    private void QueueSnooze()
    {
        var now = DateTime.Now;
        var prayer = _nextPrayer?.Name ?? "Fajr";
        var key = CheckInKey(now.Date, prayer);
        _pendingPrompt = new PendingPrompt(now.AddMinutes(10), prayer, key, _attempts.GetValueOrDefault(key) + 1);
        _angryUntil = now.AddMinutes(10);
        _stateHint = _settings.Language == "ar" ? "مؤجّل ١٠ دقائق" : "SNOOZED FOR 10 MINUTES";
        ApplyState(CapsuleState.Angry, shake: true);
    }

    private void ShowPrayerPrompt(string prayer, string key, int attempt)
    {
        if (_dialogOpen) return;
        if (IsDockMode && _dockHidden) RevealDock(animate: true);
        _dialogOpen = true;
        try
        {
            var dialog = new PrayerPromptWindow(PrayerLabel(prayer), _settings.Language, attempt) { Owner = this };
            dialog.ShowDialog();
            if (dialog.Prayed == true)
            {
                _attempts.Remove(key);
                _prayerLog.Add(key);
                PrayerLogStore.Save(_prayerLog);
                RefreshStreak();
                _nagKey = null;
                _stateHint = string.Empty;
                if (_state == CapsuleState.Angry) ApplyState(IsNextPrayerSoon(DateTime.Now) ? CapsuleState.Alert : CapsuleState.Calm, false);
                return;
            }

            if (attempt < 2)
            {
                _attempts[key] = attempt;
                _pendingPrompt = new PendingPrompt(DateTime.Now.AddMinutes(10), prayer, key, attempt + 1);
            }
            else
            {
                _attempts.Remove(key);
                _nagKey = key;
                _nagPrayer = prayer;
                _nagAttempt = attempt;
                _angryUntil = DateTime.Now.AddMinutes(2);
                _stateHint = string.Empty;
                ApplyState(CapsuleState.Angry, shake: true);
                if (_settings.GentleCursorNudge) NudgeCursorBriefly();
            }
        }
        finally { _dialogOpen = false; }
    }

    private void NudgeCursorBriefly()
    {
        if (!GetCursorPos(out var point)) return;
        SetCursorPos(point.X + 3, point.Y);
        var restore = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        restore.Tick += (_, _) => { restore.Stop(); SetCursorPos(point.X, point.Y); };
        restore.Start();
    }

    private void BuildContextMenu()
    {
        var arabic = _settings.Language == "ar";
        var menu = new ContextMenu();
        var settings = new MenuItem { Header = arabic ? "الإعدادات" : "Settings" };
        settings.Click += SettingsButton_Click;
        var snooze = new MenuItem { Header = arabic ? "تأجيل ١٠ دقائق" : "Snooze next reminder · 10 min" };
        snooze.Click += (_, _) => QueueSnooze();
        var exit = new MenuItem { Header = arabic ? "إغلاق" : "Exit" };
        exit.Click += ExitButton_Click;
        menu.Items.Add(settings);
        menu.Items.Add(snooze);
        menu.Items.Add(new Separator());
        if (_availableUpdate is { } pendingUpdate)
        {
            var install = new MenuItem { Header = arabic ? $"تثبيت التحديث {pendingUpdate.Tag}" : $"Install update {pendingUpdate.Tag}" };
            install.Click += async (_, _) => await InstallUpdateAsync();
            menu.Items.Add(install);
        }
        var checkUpdates = new MenuItem { Header = arabic ? "التحقق من التحديثات" : "Check for updates" };
        checkUpdates.Click += async (_, _) => await CheckForUpdatesAsync(userInitiated: true);
        menu.Items.Add(checkUpdates);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);
        ContextMenu = menu;
    }

    private async Task CheckForUpdatesAsync(bool userInitiated)
    {
        if (_updateCheckRunning || _updateInstalling) return;
        _updateCheckRunning = true;
        try
        {
            _lastUpdateCheck = DateTime.Now;
            _availableUpdate = _settings.AutoCheckUpdates || userInitiated ? await UpdateChecker.CheckLatestAsync() : null;
            RefreshUpdateBar();
            BuildContextMenu();
            if (userInitiated && _availableUpdate is null)
            {
                var arabic = _settings.Language == "ar";
                MessageBox.Show(this,
                    arabic ? "لا يوجد تحديث جديد، أو لا يوجد اتصال بالإنترنت حاليًا." : "No update found, or the capsule is offline right now.",
                    arabic ? "التحديثات" : "Updates", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        finally { _updateCheckRunning = false; }
    }

    private void RefreshUpdateBar()
    {
        if (_availableUpdate is not { } update)
        {
            UpdateBar.Visibility = Visibility.Collapsed;
            return;
        }
        var arabic = _settings.Language == "ar";
        UpdateBarText.Text = arabic ? $"تحديث {update.Tag} متاح" : $"Update {update.Tag} available";
        UpdateBarButton.Content = arabic ? "تحديث" : "Update";
        UpdateBarButton.IsEnabled = true;
        UpdateBar.Visibility = Visibility.Visible;
    }

    private async void UpdateBarButton_Click(object sender, RoutedEventArgs e) => await InstallUpdateAsync();

    private async Task InstallUpdateAsync()
    {
        if (_availableUpdate is not { } update || _updateInstalling) return;
        _updateInstalling = true;
        var arabic = _settings.Language == "ar";
        UpdateBarButton.IsEnabled = false;
        var progress = new Progress<int>(percent => UpdateBarText.Text = arabic
            ? $"جارٍ تنزيل {update.Tag}… {percent}%"
            : $"Downloading {update.Tag}… {percent}%");
        var installerPath = await UpdateChecker.DownloadInstallerAsync(update, progress);
        if (installerPath is null)
        {
            UpdateBarText.Text = arabic ? "تعذّر التنزيل أو فشل التحقق؛ حاول مرة أخرى." : "Download or checksum verification failed; try again.";
            UpdateBarButton.IsEnabled = true;
            _updateInstalling = false;
            return;
        }
        UpdateBarText.Text = arabic ? "تم التحقق. يبدأ المثبّت الآن…" : "Verified. Starting setup…";
        UpdateChecker.LaunchInstallerAndExit(installerPath);
    }

    private void Window_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (ContextMenu is null) BuildContextMenu();
        ContextMenu!.IsOpen = true;
        e.Handled = true;
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    [StructLayout(LayoutKind.Sequential)]
    private struct PointNative { public int X; public int Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out PointNative point);
    private static readonly IntPtr HwndBottom = new(1);
    private const uint SwpNoSize = 0x0001, SwpNoMove = 0x0002, SwpNoActivate = 0x0010;
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
}
