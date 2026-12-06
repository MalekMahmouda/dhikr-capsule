using System.Windows;

namespace DhikrCapsule.Wpf.Views;

public partial class PrayerPromptWindow : Window
{
    public bool? Prayed { get; private set; }

    public PrayerPromptWindow(string prayerName, string language, int attempt)
    {
        InitializeComponent();
        var arabic = language == "ar";
        FlowDirection = arabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Title = arabic ? "تذكير بالصلاة" : "Prayer check-in";
        PromptTitle.Text = arabic ? "تذكير لطيف" : "A gentle check-in";
        PromptText.Text = arabic
            ? $"هل صليت صلاة {ArabicPrayerName(prayerName)}؟"
            : attempt > 1 ? $"Have you prayed {prayerName}? This is your follow-up check-in."
            : $"Have you prayed {prayerName}?";
        NotYetButton.Content = arabic ? "ليس بعد" : "Not yet";
        PrayedButton.Content = arabic ? "نعم، صليت" : "Yes, I prayed";
        if (attempt >= 3)
        {
            PromptTitle.Text = arabic ? "🕌 الصلاة ما زالت تنتظر!" : "🕌 Prayer is still waiting!";
            PromptTitle.FontSize = 20;
            PromptTitle.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF5, 0xB2, 0x5F));
            PromptText.Text = arabic
                ? $"لم تصلِّ {ArabicPrayerName(prayerName)} بعد — هذا آخر تذكير (بلطف… تقريبًا)."
                : $"You still haven't prayed {prayerName}. Final reminder, mostly gentle.";
        }
    }

    private static string ArabicPrayerName(string name) => name switch
    {
        "Fajr" => "الفجر", "Dhuhr" => "الظهر", "Asr" => "العصر", "Maghrib" => "المغرب", "Isha" => "العشاء", _ => name,
    };

    private void Prayed_Click(object sender, RoutedEventArgs e)
    {
        Prayed = true;
        DialogResult = true;
    }

    private void NotYet_Click(object sender, RoutedEventArgs e)
    {
        Prayed = false;
        DialogResult = false;
    }
}
