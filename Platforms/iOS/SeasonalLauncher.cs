using UIKit;
using AlMithaq.Core.Logic;
namespace AlMithaq.Platforms.iOS;

internal static class SeasonalLauncher
{
    private static bool _changing;
    private static string? _failed;
    public static void Apply(AppSeason season)
    {
        var app = UIApplication.SharedApplication;
        var name = season == AppSeason.None ? null : "Season" + season;
        if (_changing || !app.SupportsAlternateIcons || app.ApplicationState != UIApplicationState.Active || app.AlternateIconName == name || _failed == (name ?? "Default")) return;
        _changing = true;
        // Public API only; iOS may display its standard icon-change confirmation.
        app.SetAlternateIconName(name, error =>
        {
            _changing = false;
            if (error is not null) { _failed = name ?? "Default"; System.Diagnostics.Debug.WriteLine(error); }
        });
    }
}
