using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DhikrCapsule.Core;
using DhikrCapsule.Wpf.Models;
using DhikrCapsule.Wpf.Services;

namespace DhikrCapsule.Wpf.Views;

public partial class SettingsWindow : Window
{
    private readonly WidgetSettings _current;
    public WidgetSettings? UpdatedSettings { get; private set; }

    public SettingsWindow(WidgetSettings current)
    {
        InitializeComponent();
        _current = current;
        CityBox.Text = current.City;
        LatitudeBox.Text = current.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
        LongitudeBox.Text = current.Longitude.ToString("0.####", CultureInfo.InvariantCulture);
        CursorNudgeBox.IsChecked = current.GentleCursorNudge;
        Clock24Box.IsChecked = current.Clock24Hours;
        AutoUpdatesBox.IsChecked = current.AutoCheckUpdates;
        LanguageBox.SelectedIndex = string.Equals(current.Language, "ar", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        var mode = DisplayModes.Normalize(current.DisplayMode);
        foreach (ComboBoxItem entry in DisplayModeBox.Items)
            if ((entry.Tag?.ToString() ?? "desktop") == mode) { DisplayModeBox.SelectedItem = entry; break; }
        ApplyLanguage(current.Language);
        LanguageBox.SelectionChanged += (_, _) =>
        {
            if (LanguageBox.SelectedItem is ComboBoxItem item)
                ApplyLanguage(item.Tag?.ToString() ?? "en");
        };
    }

    private void ApplyLanguage(string language)
    {
        var arabic = language == "ar";
        FlowDirection = arabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Title = arabic ? "إعدادات كبسولة الذكر" : "Dhikr Capsule settings";
        TitleLabel.Text = arabic ? "إعدادات الكبسولة" : "Capsule settings";
        SubtitleText.Text = arabic ? "اختر موقعًا محفوظًا؛ لا يتم استخدام GPS." : "Choose a saved location; GPS is not used.";
        CityLabel.Text = arabic ? "المدينة / المنطقة" : "City / region";
        LatitudeLabel.Text = arabic ? "خط العرض (من ‎−90 إلى 90)" : "Latitude (−90 to 90)";
        LongitudeLabel.Text = arabic ? "خط الطول (من ‎−180 إلى 180)" : "Longitude (−180 to 180)";
        LanguageLabel.Text = arabic ? "لغة الواجهة" : "Interface language";
        DisplayModeLabel.Text = arabic ? "مكان ظهور الكبسولة" : "Show the capsule";
        ((ComboBoxItem)DisplayModeBox.Items[0]).Content = arabic ? "على سطح المكتب فقط" : "On the desktop only";
        ((ComboBoxItem)DisplayModeBox.Items[1]).Content = arabic ? "كشريط يختفي أعلى الشاشة ويظهر عند مرور المؤشر" : "As a dock (hides at the top edge)";
        ((ComboBoxItem)DisplayModeBox.Items[2]).Content = arabic ? "فوق كل النوافذ" : "Above all windows";
        Clock24Box.Content = arabic ? "ساعة بنظام ٢٤" : "24-hour clock";
        CursorNudgeBox.Content = arabic ? "تحريك المؤشر بلطف بعد إجابة «ليس بعد» للمرة الثانية" : "Gentle cursor nudge after a second “Not yet”";
        MethodTitleText.Text = arabic ? "طريقة الحساب" : "Calculation method";
        MethodDescriptionText.Text = arabic
            ? "طريقة أم القرى: الفجر ١٨٫٥°، والعشاء بعد المغرب بـ٩٠ دقيقة؛ العصر على المذهب الشافعي. المنطقة الزمنية حسب Windows."
            : "Umm al-Qura style: Fajr 18.5°, Isha 90 min after Maghrib; Shafi’i Asr. Time zone follows Windows.";
        UpdatesTitleText.Text = arabic ? "التحديثات" : "Updates";
        UpdatesStatusText.Text = arabic
            ? $"الإصدار الحالي {UpdateChecker.CurrentVersion().ToString(3)}"
            : $"Current version {UpdateChecker.CurrentVersion().ToString(3)}";
        CheckUpdatesButton.Content = arabic ? "تحقق الآن" : "Check now";
        AutoUpdatesBox.Content = arabic ? "التحقق تلقائيًا" : "Check automatically";
        CancelButton.Content = arabic ? "إلغاء" : "Cancel";
        SaveButton.Content = arabic ? "حفظ" : "Save";
    }

    private UpdateInfo? _pendingUpdate;

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        var arabic = (LanguageBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "ar";
        if (_pendingUpdate is { } ready)
        {
            // Second click installs the update that the first click found.
            CheckUpdatesButton.IsEnabled = false;
            UpdatesStatusText.Text = arabic ? $"جارٍ تنزيل {ready.Tag} والتحقق منه…" : $"Downloading and verifying {ready.Tag}…";
            var installerPath = await UpdateChecker.DownloadInstallerAsync(ready);
            if (installerPath is null)
            {
                UpdatesStatusText.Text = arabic ? "تعذّر التنزيل أو فشل التحقق؛ حاول مرة أخرى." : "Download or checksum verification failed; try again.";
                CheckUpdatesButton.IsEnabled = true;
                return;
            }
            UpdateChecker.LaunchInstallerAndExit(installerPath);
            return;
        }

        CheckUpdatesButton.IsEnabled = false;
        UpdatesStatusText.Text = arabic ? "جارٍ التحقق من التحديثات…" : "Checking for updates…";
        var update = await UpdateChecker.CheckLatestAsync();
        CheckUpdatesButton.IsEnabled = true;
        if (update is null)
        {
            UpdatesStatusText.Text = arabic
                ? $"الإصدار {UpdateChecker.CurrentVersion().ToString(3)} هو الأحدث (أو لا يوجد اتصال حاليًا)."
                : $"Version {UpdateChecker.CurrentVersion().ToString(3)} is the latest (or the capsule is offline).";
            return;
        }
        _pendingUpdate = update;
        UpdatesStatusText.Text = arabic ? $"تحديث {update.Tag} متاح." : $"Update {update.Tag} is available.";
        CheckUpdatesButton.Content = arabic ? "تنزيل وتثبيت" : "Download & install";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var city = CityBox.Text.Trim();
        if (city.Length == 0 || !double.TryParse(LatitudeBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
            || !double.TryParse(LongitudeBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude)
            || latitude is < -90 or > 90 || longitude is < -180 or > 180)
        {
            var arabic = (LanguageBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "ar";
            MessageBox.Show(this,
                arabic ? "أدخل مدينة وإحداثيات صحيحة (خط العرض من ‎−90 إلى 90 وخط الطول من ‎−180 إلى 180)."
                    : "Enter a city and valid coordinates (latitude −90 to 90, longitude −180 to 180).",
                arabic ? "تحقق من الموقع" : "Check location", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var language = (LanguageBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "en";
        UpdatedSettings = new WidgetSettings
        {
            City = city,
            Latitude = latitude,
            Longitude = longitude,
            Language = language,
            GentleCursorNudge = CursorNudgeBox.IsChecked == true,
            AutoCheckUpdates = AutoUpdatesBox.IsChecked == true,
            DisplayMode = (DisplayModeBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "desktop",
            Clock24Hours = Clock24Box.IsChecked == true,
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
