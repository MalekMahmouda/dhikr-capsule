using System.Windows;
using DhikrCapsule.Wpf.Models;
using DhikrCapsule.Wpf.Services;

namespace DhikrCapsule.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        ThemeService.Apply(SettingsStore.Load().Theme);
        // Log crashes without changing how they behave, so a silent failure leaves a trace.
        DispatcherUnhandledException += (_, args) => CapsuleLog.Write("ui crash", args.Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            CapsuleLog.Write("background task crash", args.Exception);
            args.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            CapsuleLog.Write("fatal crash", args.ExceptionObject as Exception);
        base.OnStartup(e);
    }
}
