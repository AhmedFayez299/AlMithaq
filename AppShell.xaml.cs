#if !IOS
using AlMithaq.Shared.Controls;

namespace AlMithaq;

public partial class AppShell : FlyoutPage
{
    private readonly AppNavigator _navigator;
    public AppShell(AppNavigator navigator)
    {
        _navigator = navigator;
        StartupTrace.Write("Root constructor begin");
        InitializeComponent(); Title = "الميثاق"; Ui.ThemeProperty(this,BackgroundColorProperty,"AppPaper");
        FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover;
        var header = new MenuBrandHeader();
        var menu = Ui.Stack(); menu.Spacing = 4;
        var buttons = new Dictionary<string, NavigationMenuItem>();
        var items = AppMenuCatalog.Items;
        string? group = null;
        foreach (var item in items)
        {
            if (group != item.Group) { group = item.Group; menu.Add(MenuBrandHeader.Group(group)); }
            var button = new NavigationMenuItem(item.Title, item.Caption, item.Glyph, () => navigator.GoToAsync(item.Route));
            buttons[item.Route] = button; menu.Add(button);
        }
        navigator.Navigated += route =>
        {
            ExitSnackbar.Reset();
            foreach (var pair in buttons)
            {
                pair.Value.SetSelected(pair.Key == route);
            }
        };
        var separator = new BoxView { HeightRequest = 1 }; Ui.ThemeProperty(separator, BoxView.ColorProperty, "AppStroke");
        var footerTitle = Ui.Label("الميثاق", 12, true);
        var footerNote = Ui.Label("لحظات تقربك... وتملأ يومك طمأنينة", 10); Ui.ThemeProperty(footerNote, Label.TextColorProperty, "AppMuted");
        var version = Ui.Label($"الإصدار {AppInfo.Current.VersionString}", 10); Ui.ThemeProperty(version, Label.TextColorProperty, "AppMuted");
        var footer = Ui.Stack(separator, Ui.Row(footerTitle,version), footerNote); footer.Spacing = 3; footer.Padding = new Thickness(8, 6, 8, 2);
        var layout = new Grid { Padding = new Thickness(14, 12, 14, 10), RowSpacing = 10, RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
        layout.Add(header); layout.Add(new ScrollView { Content = menu }, 0, 1); layout.Add(footer, 0, 2);
        Flyout = new ContentPage { Title = "الميثاق", BackgroundColor = Ui.Paper, Content = layout, FlowDirection = FlowDirection.RightToLeft };
        Ui.ThemeProperty(Flyout, ContentPage.BackgroundColorProperty, "AppPaper");
        StartupTrace.Write("Flyout menu ready");
        navigator.Attach(this);
        if (Preferences.Get("salawat.notification-open", false)) Dispatcher.Dispatch(async () => await OpenSalawatAsync());
        if (Preferences.Get("qiyam.notification-open", false)) Dispatcher.Dispatch(async () => await OpenQiyamAsync());
        if (Preferences.Get("wird.notification-open", false)) Dispatcher.Dispatch(async () => await OpenWirdAsync());
        if (Preferences.Get("kinship.notification-open",false)) Dispatcher.Dispatch(async()=>await OpenKinshipAsync());
        AlMithaq.Features.Kinship.KinshipCoordinator.Refresh();
        FlowDirection = FlowDirection.RightToLeft;
        StartupTrace.Write("Root constructor complete");
    }
    public async Task OpenWirdAsync()
    {
        Preferences.Remove("wird.notification-open");
        if (AlMithaq.Features.Quran.Services.DailyWirdStore.Load() is not { } plan) return;
        Preferences.Set("quran.wird-page.request", plan.StartPage); await _navigator.GoToAsync("quran");
    }
    public Task OpenKinshipAsync(){Preferences.Remove("kinship.notification-open");return _navigator.GoToAsync("kinship");}
    public Task OpenSalawatAsync() { Preferences.Remove("salawat.notification-open"); return _navigator.GoToAsync("settings"); }
    public Task OpenQiyamAsync()
    {
        Preferences.Remove("qiyam.notification-open"); return _navigator.GoToAsync("qiyam");
    }
    public Task GoBackAsync() => _navigator.GoBackAsync();
    protected override bool OnBackButtonPressed()
    {
        if (IsPresented) { ExitSnackbar.Reset(); IsPresented = false; return true; }
        if (Detail is NavigationPage current && current.CurrentPage is ContentPage content && PopupSheet.Dismiss(content)) { ExitSnackbar.Reset(); return true; }
        if (base.OnBackButtonPressed()) { ExitSnackbar.Reset(); return true; }
        if (Detail is NavigationPage navigation && navigation.CurrentPage is not AlMithaq.Pages.HomePage)
        { _ = _navigator.GoBackAsync(); return true; }
        _ = ExitSnackbar.ShowAsync((Detail as NavigationPage)?.CurrentPage as ContentPage); return true;
    }
}


#endif

