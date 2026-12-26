using Android.Content;
using Android.Content.PM;
using AlMithaq.Core.Logic;
namespace AlMithaq.Platforms.Android;

internal static class SeasonalLauncher
{
    private static readonly string[] Names = ["Default", "Ramadan", "Fitr", "Adha", "Mawlid"];
    public static void Apply(AppSeason season)
    {
        var context = global::Android.App.Application.Context;
        var manager = context.PackageManager;
        if (manager is null || context.PackageName is not { } package) return;
        var selected = season == AppSeason.None ? "Default" : season.ToString();
        ComponentName Component(string name) => new(package, "com.almithaq.launcher." + name);
        // Enable the replacement first: never leave the application without a launcher entry.
        var target = Component(selected);
        if (manager.GetComponentEnabledSetting(target) != ComponentEnabledState.Enabled)
            manager.SetComponentEnabledSetting(target, ComponentEnabledState.Enabled, ComponentEnableOption.DontKillApp);
        foreach (var name in Names.Where(x => x != selected))
        {
            var component = Component(name);
            if (manager.GetComponentEnabledSetting(component) != ComponentEnabledState.Disabled)
                manager.SetComponentEnabledSetting(component, ComponentEnabledState.Disabled, ComponentEnableOption.DontKillApp);
        }
    }
}
