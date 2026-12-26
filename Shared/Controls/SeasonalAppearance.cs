using AlMithaq.Core.Logic;
namespace AlMithaq.Shared.Controls;

public static class SeasonalAppearance
{
    public static AppSeason Current
    {
        get
        {
#if DEBUG
            // Emulator QA only; absent from Release builds and never changes the device clock.
            if (Enum.TryParse<AppSeason>(Preferences.Get("seasonal.preview", ""), true, out var preview)) return preview;
#endif
            return SeasonalCalendar.ForDate(DateTime.Now);
        }
    }
    public static string? Artwork(AppSeason season) => SeasonalCalendar.Key(season) is { } key ? $"season_{key}.png" : null;
    public static string? GreetingArtwork(int art) => art switch
    {
        16 => Artwork(AppSeason.Ramadan), 17 => Artwork(AppSeason.Fitr),
        18 => Artwork(AppSeason.Adha), 19 => Artwork(AppSeason.Mawlid), _ => null
    };
    public static void RefreshLauncher()
    {
        try
        {
#if ANDROID
            AlMithaq.Platforms.Android.SeasonalLauncher.Apply(Current);
#elif IOS
            AlMithaq.Platforms.iOS.SeasonalLauncher.Apply(Current);
#endif
        }
        catch (Exception error) { System.Diagnostics.Debug.WriteLine($"Seasonal icon: {error.Message}"); }
    }
}

// A single sculpted transparent asset replaces the flat trim and generic outlined card.
public sealed class SeasonalHomeBanner : ContentView
{
    private readonly Image _banner = new() { Aspect = Aspect.AspectFit, InputTransparent = true };
    private readonly Label _title = new()
    {
        FontFamily = "Almarai-Bold", FontSize = 15, TextColor = Color.FromArgb("#123F34"),
        HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
        MaxLines = 1, FontAutoScalingEnabled = false, InputTransparent = true
    };
    private readonly Label _hint = new()
    {
        Text = "صمّم تهنئتك وشاركها", FontFamily = "Almarai-Regular", FontSize = 10,
        TextColor = Color.FromArgb("#725326"), HorizontalTextAlignment = TextAlignment.Center,
        MaxLines = 1, FontAutoScalingEnabled = false, InputTransparent = true
    };
    private readonly SeasonalParticles _effects = new();
    private (long Visit, long Session)? _played;
    private AppSeason? _shown;
    private AppSeason _current;
    private bool _opening;
    public SeasonalHomeBanner()
    {
        IsVisible = false; HeightRequest = 70;
        var words = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, TranslationY = 7, InputTransparent = true };
        words.Add(_title); words.Add(_hint);
        var layout = new Grid { FlowDirection = FlowDirection.LeftToRight, InputTransparent = true, CascadeInputTransparent = true,
            ColumnDefinitions = { new(new GridLength(.26, GridUnitType.Star)), new(new GridLength(.57, GridUnitType.Star)), new(new GridLength(.17, GridUnitType.Star)) } };
        layout.Add(_banner); Grid.SetColumnSpan(_banner, 3); layout.Add(words, 1);
        layout.Add(_effects); Grid.SetColumnSpan(_effects, 3); Content = layout;
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (_opening || _current == AppSeason.None) return;
            _opening = true;
            try
            {
                var page = new AlMithaq.Features.Kinship.GreetingCardPage(SeasonalCalendar.Key(_current));
                await Navigation.PushModalAsync(new NavigationPage(page) { BarBackgroundColor = Ui.Green, BarTextColor = Colors.White, FlowDirection = FlowDirection.RightToLeft });
            }
            finally { _opening = false; }
        };
        GestureRecognizers.Add(tap);
    }
    public void Celebrate(long visit)
    {
        if (!IsVisible || _current == AppSeason.None) return;
        var key = (visit, App.ForegroundSession);
        if (_played == key) return;
        _played = key; _effects.Play(_current);
    }
    public void StopCelebration() => _effects.Stop();
    public void Refresh()
    {
        var current = SeasonalAppearance.Current;
        if (_shown == current) return;
        _effects.Stop(); _shown = _current = current; IsVisible = current != AppSeason.None;
        _title.Text = current == AppSeason.Mawlid ? "المولد النبوي الشريف" : SeasonalCalendar.Title(current);
        // The full salawat has taller Arabic marks; keep it clear of the lower gold trim.
        _title.TranslationY = _hint.TranslationY = current == AppSeason.Mawlid ? -4 : 0;
        _hint.Text = current == AppSeason.Mawlid ? "اللهم صلِّ وسلِّم على نبينا محمد" : "صمّم تهنئتك وشاركها";
        _banner.Source = SeasonalCalendar.Key(current) is { } key ? $"season_banner_{key}.png" : null;
        SemanticProperties.SetDescription(this, _title.Text + " — افتح بطاقة التهنئة وشاركها");
    }
}
