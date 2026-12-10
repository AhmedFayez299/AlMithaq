#if IOS
using AlMithaq.Shared.Controls;
using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;

namespace AlMithaq;

public sealed class AppShell : Microsoft.Maui.Controls.NavigationPage
{
    private readonly AppNavigator _navigator;
    private ContentPage? _menu;
    private bool _openingMenu;
    private BackGestureDelegate? _backGestureDelegate;
    private sealed class BackGestureDelegate(UIKit.UINavigationController navigation, Func<bool> allowsBack) : UIKit.UIGestureRecognizerDelegate
    {
        public override bool ShouldBegin(UIKit.UIGestureRecognizer recognizer) =>
            allowsBack() && navigation.ViewControllers is { Length: > 1 } && navigation.PresentedViewController is null &&
            navigation.TopViewController?.IsBeingDismissed != true;
    }
    private static UIKit.UINavigationController? FindNavigation(UIKit.UIViewController? controller)
    {
        if (controller is UIKit.UINavigationController navigation) return navigation;
        if (controller is null) return null;
        foreach (var child in controller.ChildViewControllers)
            if (FindNavigation(child) is { } found) return found;
        return null;
    }
    private void UpdateBackGesture()
    {
        var navigation = FindNavigation((Window?.Handler?.PlatformView as UIKit.UIWindow)?.RootViewController);
        if (navigation?.InteractivePopGestureRecognizer is not { } gesture) return;
        _backGestureDelegate ??= new BackGestureDelegate(navigation, () => CurrentPage is not QuranPage);
        gesture.Delegate = _backGestureDelegate;
        gesture.Enabled = CurrentPage is not QuranPage && Navigation.NavigationStack.Count > 1;
    }
    public AppShell(AppNavigator navigator) : base(navigator.CreateHome())
    {
        _navigator = navigator;
        BarBackgroundColor = Ui.Green; BarTextColor = Colors.White; Ui.ThemeProperty(this,BackgroundColorProperty,"AppPaper");
        FlowDirection = FlowDirection.LeftToRight;
        navigator.Attach(this);
        Pushed += (_, _) => Dispatcher.Dispatch(UpdateBackGesture);
        Popped += (_, _) => Dispatcher.Dispatch(UpdateBackGesture);
        PoppedToRoot += (_, _) => Dispatcher.Dispatch(UpdateBackGesture);
        HandlerChanged += (_, _) => Dispatcher.Dispatch(UpdateBackGesture);
    }

    private bool _checkedLaunchRequests;
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Dispatcher.Dispatch(UpdateBackGesture);

        if (Window is { } window) _ = Platforms.iOS.AppStoreUpdates.CheckAsync(window);
        if (_checkedLaunchRequests) return;
        _checkedLaunchRequests = true;
        Dispatcher.Dispatch(async () =>
        {
            if (Preferences.Get("adhan.notification-open", false)) await OpenAdhanAsync();
            if (Preferences.Get("salawat.notification-open", false)) await OpenSalawatAsync();
            if (Preferences.Get("qiyam.notification-open", false)) await OpenQiyamAsync();
            if (Preferences.Get("wird.notification-open", false)) await OpenWirdAsync();
            if (Preferences.Get("kinship.notification-open",false)) await OpenKinshipAsync();
        });
    }




    public async Task ShowMenuAsync()
    {
        if (_menu is not null || _openingMenu) return;
        _openingMenu = true;
        try
        {
            var menu = new ContentPage { BackgroundColor = Color.FromArgb("#99061C15"), FlowDirection = FlowDirection.RightToLeft };
            var items = Ui.Stack(); items.Spacing = 4;
            var header = new MenuBrandHeader(CloseMenuAsync);
            var routes = AlMithaq.Shared.Controls.AppMenuCatalog.Items;
            string? group = null;
            foreach (var route in routes)
            {
                if (group != route.Group) { group = route.Group; items.Add(MenuBrandHeader.Group(group)); }
                items.Add(new NavigationMenuItem(route.Title,route.Caption,route.Glyph,()=>_navigator.GoToAsync(route.Route)));
            }
            var separator = new BoxView { HeightRequest = 1 }; Ui.ThemeProperty(separator, BoxView.ColorProperty, "AppStroke");
            var footerTitle = Ui.Label("الميثاق", 12, true);
            var footerNote = Ui.Label("لحظات تقربك... وتملأ يومك طمأنينة", 10); Ui.ThemeProperty(footerNote, Label.TextColorProperty, "AppMuted");
            var version = Ui.Label($"الإصدار {AppInfo.Current.VersionString}", 10); Ui.ThemeProperty(version, Label.TextColorProperty, "AppMuted");
            var footer = Ui.Stack(separator,Ui.Row(footerTitle,version),footerNote); footer.Spacing = 3;
            footer.FlowDirection = FlowDirection.RightToLeft;
            var layout = new Grid { RowSpacing = 10, FlowDirection = FlowDirection.RightToLeft,
                RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
            layout.Add(header); layout.Add(new Microsoft.Maui.Controls.ScrollView { Content = items }, 0, 1); layout.Add(footer, 0, 2);
            var overlay = new Grid { FlowDirection = FlowDirection.LeftToRight };
            var dismiss = new Button { BackgroundColor = Colors.Transparent };
            dismiss.Clicked += async (_, _) => await CloseMenuAsync();
            SemanticProperties.SetDescription(dismiss, "إغلاق القائمة");
            overlay.Add(dismiss);
            var panel = new Border
            {
                WidthRequest = Math.Min(340, Math.Max(240, Width - 48)), HorizontalOptions = LayoutOptions.End,
                Padding = new Thickness(16, 16), StrokeThickness = 0, BackgroundColor = Ui.Paper,
                Content = layout
            };
            Ui.ThemeProperty(panel, Border.BackgroundColorProperty, "AppPaper");
            overlay.Add(panel); menu.Content = overlay;
            menu.On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.OverFullScreen);
            _menu = menu;
            try { await Navigation.PushModalAsync(menu, false); }
            catch { _menu = null; throw; }
        }
        finally { _openingMenu = false; }
    }

    public async Task CloseMenuAsync()
    {
        if (_menu is not { } menu || Navigation.ModalStack.LastOrDefault() != menu) return;
        await Navigation.PopModalAsync(false); _menu = null;
    }

    public async Task OpenAdhanAsync()
    {
        Preferences.Remove("adhan.notification-open");
        var position = Preferences.Get("adhan.notification-resume-seconds", 29.8);
        var voice = Preferences.Get("adhan.notification-voice", Features.PrayerTimes.Services.AdhanSettings.Voice);
        Preferences.Remove("adhan.notification-resume-seconds");
        Preferences.Remove("adhan.notification-voice");
        await _navigator.GoToAsync("settings");
        Platforms.iOS.ReminderAudio.Play(Features.PrayerTimes.Services.AdhanSettings.AudioName(voice),
            Features.PrayerTimes.Services.AdhanSettings.AudioExtension(voice), Features.PrayerTimes.Services.AdhanSettings.Volume, position);
    }

    public Task GoBackAsync() => _navigator.GoBackAsync();
    public Task OpenKinshipAsync(){Preferences.Remove("kinship.notification-open");return _navigator.GoToAsync("kinship");}
    public Task OpenSalawatAsync() { Preferences.Remove("salawat.notification-open"); return _navigator.GoToAsync("settings"); }
    public Task OpenQiyamAsync() { Preferences.Remove("qiyam.notification-open"); return _navigator.GoToAsync("qiyam"); }
    public Task OpenWirdAsync()
    {
        Preferences.Remove("wird.notification-open");
        if (Features.Quran.Services.DailyWirdStore.Load() is not { } plan) return Task.CompletedTask;
        Preferences.Set("quran.wird-page.request", plan.StartPage); return _navigator.GoToAsync("quran");
    }
}

#endif
