#if IOS
using AlMithaq.Core.Abstractions;

namespace AlMithaq;

// UIKit owns one navigation controller; do not swap cached NavigationPage controllers.
public sealed class AppNavigator(IServiceProvider services) : IAppNavigator, IDisposable
{
    private readonly Dictionary<string, ContentPage> _pages = [];
    private readonly SemaphoreSlim _navigation = new(1, 1);
    private AppShell? _host;
    private bool _disposed;
    public event Action<string>? Navigated;

    internal ContentPage CreateHome() => Resolve("home");

    public void Attach(AppShell host)
    {
        _host = host;
        host.Popped += (_, _) => NotifyCurrent();
        host.PoppedToRoot += (_, _) => NotifyCurrent();
    }

    public Task GoToAsync(string route) => MainThread.InvokeOnMainThreadAsync(() => NavigateAsync(route));
    public Task GoBackAsync() => MainThread.InvokeOnMainThreadAsync(() => NavigateAsync(null));

    private ContentPage Resolve(string route)
    {
        if (_pages.TryGetValue(route, out var page)) return page;
        page = route switch
        {
            "home" => services.GetRequiredService<HomePage>(), "quran" => services.GetRequiredService<QuranPage>(),
            "guide" => new GuidePage(), "qiyam" => services.GetRequiredService<QiyamPage>(),
            "khatmah" => services.GetRequiredService<KhatmahPage>(), "hifz" => services.GetRequiredService<MemorizationPage>(),
            "hadith" => services.GetRequiredService<AlMithaq.Features.Hadith.HadithPage>(),
                "sunnah" => new AlMithaq.Features.Sunnah.SunnahPage(this),
                "kinship" => new AlMithaq.Features.Kinship.KinshipPage(this),
                "mosques" => new AlMithaq.Features.Mosques.MosquesPage(),
                "achievements" => new AchievementsPage(this, services.GetRequiredService<AlMithaq.Features.Azkar.Services.AzkarRepository>()),
            "azkar" => services.GetRequiredService<AzkarPage>(), "prayer" => services.GetRequiredService<PrayerTimesPage>(),
            "qibla" => services.GetRequiredService<QiblaPage>(), "tasbeeh" => services.GetRequiredService<TasbeehPage>(),
            "settings" => services.GetRequiredService<SettingsPage>(), "sources" => services.GetRequiredService<SourcesPage>(),
            "zakat" => services.GetRequiredService<ZakatPage>(), _ => throw new ArgumentOutOfRangeException(nameof(route))
        };
        AlMithaq.Shared.Controls.BottomNavigation.Attach(page, this, route);
        _pages.Add(route, page);
        return page;
    }

    private async Task NavigateAsync(string? route)
    {
        await _navigation.WaitAsync();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_host is null) return;
            if (route is null)
            {
                await _host.CloseMenuAsync();
                if (_host.Navigation.NavigationStack.Count > 1) await _host.PopAsync(true);
                return;
            }
            route = route.Trim('/');
            await _host.CloseMenuAsync();
            var page = Resolve(route);
            if(page is AlMithaq.Features.Kinship.KinshipPage kinship)kinship.ApplyRequest();
            if (page is QuranPage reader)
            {
                if (_host.CurrentPage != page) reader.PrepareSectionEntry();
                else if (!Preferences.Get("quran.resume.request", false) && Preferences.Get("quran.wird-page.request", 0) == 0 && string.IsNullOrEmpty(Preferences.Get("quran.practice.request", ""))) reader.ShowLibrary();
            }
            if (_host.CurrentPage != page)
            {
                if (_host.Navigation.NavigationStack.Contains(page))
                {
                    while (_host.CurrentPage != page && _host.Navigation.NavigationStack.Count > 1)
                        await _host.PopAsync(false);
                }
                else await _host.PushAsync(page, true);
            }
            Navigated?.Invoke(route);
        }
        finally { _navigation.Release(); }
    }

    private void NotifyCurrent()
    {
        if (_host is null) return;
        var route = _pages.FirstOrDefault(pair => ReferenceEquals(pair.Value, _host.CurrentPage)).Key;
        if (route is not null) Navigated?.Invoke(route);
    }

    public void Dispose() { _disposed = true; _host = null; _pages.Clear(); Navigated = null; }
}

#endif
