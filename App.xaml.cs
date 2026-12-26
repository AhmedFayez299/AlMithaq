namespace AlMithaq;
public partial class App : Application
{
    public static long ForegroundSession { get; private set; }
    public static event Action? Foregrounded;
    private readonly IServiceProvider _services;
    public App(IServiceProvider services)
    {
        _services = services;
#if IOS
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("ar");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("ar");
#endif
        InitializeComponent();
        AlMithaq.Shared.Controls.AppAppearance.Apply(AlMithaq.Shared.Controls.AppAppearance.Selection, false, this);
        RequestedThemeChanged += (_, _) => { if (AlMithaq.Shared.Controls.AppAppearance.Selection == 0) AlMithaq.Shared.Controls.AppAppearance.Apply(0, false); };
    }
    protected override Window CreateWindow(IActivationState? activationState)
    {
        StartupTrace.Write("CreateWindow begin");
        // Android can recreate the activity/window while retaining the Application process.
        // Navigation pages belong to one window and must never be reused in another.
        var scope = _services.CreateScope();
        var launch = new BrandLaunchPage(() => new AppShell(scope.ServiceProvider.GetRequiredService<AppNavigator>()));
        var window = new Window(launch);
        Features.PrayerTimes.Services.PrayerRefreshCoordinator.Request();
        window.Activated += (_, _) => MainThread.BeginInvokeOnMainThread(Shared.Controls.SeasonalAppearance.RefreshLauncher);
        window.Stopped += (_, _) =>
        {
            launch.Suspend();
#if IOS
            Platforms.iOS.PrayerRefreshTask.Schedule();
#endif
        };
        window.Resumed += (_, _) =>
        {
            MainThread.BeginInvokeOnMainThread(Shared.Controls.SeasonalAppearance.RefreshLauncher);
            ForegroundSession++;
            launch.Resume();
            Foregrounded?.Invoke();
            Features.PrayerTimes.Services.PrayerRefreshCoordinator.Request();
            Features.Kinship.KinshipCoordinator.Refresh();
        };
#if IOS
        window.Activated += (_, _) =>
        {
            _ = Platforms.iOS.LocalReminders.RefreshAsync();
            _ = Platforms.iOS.AppStoreUpdates.CheckAsync(window);
        };
#endif
        window.Destroying += (_, _) => { launch.Suspend(); scope.Dispose(); };
        return window;
    }
}
