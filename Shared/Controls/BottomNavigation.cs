using AlMithaq.Core.Abstractions;
using System.Runtime.CompilerServices;

namespace AlMithaq.Shared.Controls;

public static class BottomNavigation
{
    private sealed record Entry(View Bar, View? ReaderHeader);
    private static readonly ConditionalWeakTable<ContentPage, Entry> Entries = new();

    public static void Attach(ContentPage page, IAppNavigator navigator, string route)
    {
        if (Entries.TryGetValue(page, out _)) return;
        var bar = new Grid
        {
            FlowDirection = FlowDirection.RightToLeft, ColumnSpacing = 3, Padding = new Thickness(8, 5),
            ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) }
        };
        var items = new[] { ("الرئيسية", "\uf015", "home"), ("المصحف", "\uf518", "quran"), ("إنجازاتي", "\uf080", "achievements"), ("الأذكار", "\uf1ce", "azkar"), ("الإعدادات", "\uf013", "settings") };
        for (var i = 0; i < items.Length; i++)
        {
            var (title, glyph, destination) = items[i];
            var icon = Ui.Label(glyph, 19); icon.FontFamily = "FontIconSolid";
            icon.HorizontalTextAlignment = TextAlignment.Center;
            var label = Ui.Label(title, 11, destination == route); label.HorizontalTextAlignment = TextAlignment.Center;
            var kind = destination switch { "quran" => "book", "azkar" => "lantern", "achievements" => "bars", "more" => "squares", _ => "" };
            View iconView = kind.Length == 0 ? icon : new HomeNavigationIcon(kind) { WidthRequest = 23, HeightRequest = 23, HorizontalOptions = LayoutOptions.Center };
            var body = Ui.Stack(iconView, label); body.Spacing = 1;
            var cell = new Border { Content = body, StrokeThickness = 0, Padding = new Thickness(3, 5), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 } };
            if (destination == route) Ui.ThemeProperty(cell, Border.BackgroundColorProperty, "HomeSelected");
            else cell.BackgroundColor = Colors.Transparent;
            Ui.ThemeProperty(icon, Label.TextColorProperty, destination == route ? "AppAccent" : "AppInk");
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                if (destination == "more")
                {
#if IOS
                    if (page.Window?.Page is AppShell shell) await shell.ShowMenuAsync();
#else
                    if (page.Window?.Page is FlyoutPage shell) shell.IsPresented = true;
#endif
                }
                else
                {
                    if(destination=="achievements"&&page is AchievementsPage achievements){await achievements.ShowTodayAsync();return;}
                    if(destination=="achievements")Preferences.Set("achievements.week.request",false);
                    await navigator.GoToAsync(destination);
                }
            };
            cell.GestureRecognizers.Add(tap); SemanticProperties.SetDescription(cell, title);
            bar.Add(cell, i);
        }
        var card = Ui.Card(bar); card.Margin = 0; card.Padding = 0;
        Ui.ThemeProperty(card, Border.BackgroundColorProperty, "HomeCard");
        Ui.ThemeProperty(card, Border.StrokeProperty, "HomeStrokeBrush");
        Ui.ThemeProperty(card, Border.StrokeThicknessProperty, "HomeStrokeWidth");
        View? readerHeader = null;
#if ANDROID
        if (page is AlMithaq.Pages.QuranPage)
        {
            // Keep the native toolbar fixed for this cached NavigationPage. Changing
            // its visibility while system bars resize the window clips the bottom dock.
            NavigationPage.SetHasNavigationBar(page, false);
            page.SafeAreaEdges = SafeAreaEdges.None;
            var title = Ui.Label(page.Title, 18, true);
            title.TextColor = Colors.White;
            title.HorizontalTextAlignment = TextAlignment.Center;
            title.VerticalTextAlignment = TextAlignment.Center;
            title.MaxLines = 1;
            title.SetBinding(Label.TextProperty, new Binding(nameof(ContentPage.Title), source: page));
            var header = new Grid { FlowDirection = FlowDirection.LeftToRight, HeightRequest = 56, BackgroundColor = Ui.Green,
                ColumnDefinitions = { new(48), new(GridLength.Star), new(48), new(56) } };
            var backdrop = new HeaderBackdrop(); Grid.SetColumnSpan(backdrop, 4); header.Add(backdrop);
            var back = Ui.Icon("\uf053", "رجوع", async () =>
            {
                if (PopupSheet.Dismiss(page) || page.SendBackButtonPressed()) return;
                await navigator.GoBackAsync();
            });
            back.TextColor = Colors.White;
            var menu = Ui.Icon("\uf0c9", "القائمة الرئيسية", () =>
            {
                if (page.Window?.Page is FlyoutPage flyout) flyout.IsPresented = true;
                return Task.CompletedTask;
            });
            menu.TextColor = Colors.White;
            header.Add(back); header.Add(title, 1); header.Add(Ui.ThemeToggle(), 2); header.Add(menu, 3);
            readerHeader = header;
        }
#endif
        Entries.Add(page, new(card, readerHeader));
        var wrapping = false;
        void Wrap()
        {
            if (wrapping || page.Content is null || Contains(page.Content, card)) return;
            wrapping = true;
            try
            {
                var content = page.Content; page.Content = null;
                if (content.Parent is Layout previous) previous.Remove(content);
                // The same bar can be reused when the Quran index and reader swap content.
                if (card.Parent is Layout old) old.Remove(card);
                if (readerHeader?.Parent is Layout oldHeader) oldHeader.Remove(readerHeader);
                page.Content = new NavigationViewport(content, card, readerHeader);
            }
            finally { wrapping = false; }
        }
        page.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ContentPage.Content)) Wrap(); };
        Wrap();
        page.Appearing += (_, _) =>
        {
            Wrap();
            if (page is not AlMithaq.Pages.QuranPage)
            {
                card.IsVisible = true;
                page.SafeAreaEdges = SafeAreaEdges.All;
#if ANDROID
                AlMithaq.Platforms.Android.ReaderPresentation.SetImmersive(false);
#endif
            }
            page.Dispatcher.Dispatch(() =>
            {
                if (page.Content is Layout layout) layout.InvalidateMeasure();
#if ANDROID
                if (page.Handler?.PlatformView is global::Android.Views.View native)
                { native.RequestApplyInsets(); native.RequestLayout(); }
#endif
            });
        };
    }
    private static bool Contains(IVisualTreeElement root, IVisualTreeElement target)
    {
        if (ReferenceEquals(root, target)) return true;
        // Logical content stays reliable while cached native handlers detach and reattach.
        if (root is Layout layout) return layout.Children.OfType<IVisualTreeElement>().Any(child => Contains(child, target));
        if (root is ContentView content && content.Content is { } childView) return Contains(childView, target);
        if (root is ScrollView scroll && scroll.Content is { } scrollContent) return Contains(scrollContent, target);
        if (root is Border border && border.Content is { } borderContent) return Contains(borderContent, target);
        return root.GetVisualChildren().Any(child => Contains(child, target));
    }

    public static void RefreshViewport(ContentPage page)
    {
        if (page.Content is Layout layout) layout.InvalidateMeasure();
#if ANDROID
        if (page.Handler?.PlatformView is global::Android.Views.View native)
        { native.RequestApplyInsets(); native.RequestLayout(); }
#endif
    }

    public static void SetReaderTools(ContentPage page, bool visible)
    {
        if (Entries.TryGetValue(page, out var entry))
        {
            entry.Bar.IsVisible = visible;
            if (entry.ReaderHeader is not null) entry.ReaderHeader.IsVisible = visible;
        }
    }
}

// WebView can retain its previous full-screen desired height. Anchor the dock to
// the allocated viewport, rather than letting that desired height move it below it.
internal sealed class NavigationViewport : Microsoft.Maui.Controls.Layout
{
    internal View Body { get; }
    internal View Dock { get; }
    internal View? Header { get; }
    internal bool KeyboardVisible { get; private set; }
    public NavigationViewport(View body, View dock, View? header)
    {
        Body = body; Dock = dock; Header = header; IsClippedToBounds = true; SafeAreaEdges = SafeAreaEdges.None;
        if (header is not null) Children.Add(header);
        Children.Add(body); Children.Add(dock);
#if ANDROID
        AlMithaq.Platforms.Android.KeyboardViewportObserver.Attach(this, visible =>
        {
            KeyboardVisible = visible;
            ApplyKeyboardDockVisibility();
            InvalidateMeasure();
        });
#endif
    }
    private void ApplyKeyboardDockVisibility()
    {
#if ANDROID
        if (Dock.Handler?.PlatformView is global::Android.Views.View native)
            native.Visibility = !KeyboardVisible && Dock.IsVisible
                ? global::Android.Views.ViewStates.Visible : global::Android.Views.ViewStates.Invisible;
#endif
    }
    protected override Microsoft.Maui.Layouts.ILayoutManager CreateLayoutManager() => new Manager(this);
    private sealed class Manager(NavigationViewport host) : Microsoft.Maui.Layouts.LayoutManager(host)
    {
        private Thickness SystemPadding()
        {
#if ANDROID
            // Reserve the requested bars synchronously. Their visibility animation
            // must not resize the MAUI page a second time after the reader reflows.
            if (host.Header is { IsVisible: true } &&
                Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView is { } decor &&
                global::AndroidX.Core.View.ViewCompat.GetRootWindowInsets(decor) is { } insets)
            {
                var bars = insets.GetInsetsIgnoringVisibility(global::AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars() |
                    global::AndroidX.Core.View.WindowInsetsCompat.Type.DisplayCutout());
                if (bars is null) return Thickness.Zero;
                var density = decor.Resources?.DisplayMetrics?.Density ?? 1;
                var origin = new int[2];
                if (host.Handler?.PlatformView is global::Android.Views.View native && native.Height > 0)
                {
                    native.GetLocationOnScreen(origin);
                    // NavigationPage can already reserve an edge on older Android.
                    // Subtract it so the same status/navigation bar is never counted twice.
                    return new Thickness(Math.Max(0, bars.Left - origin[0]) / density,
                        Math.Max(0, bars.Top - origin[1]) / density,
                        Math.Max(0, bars.Right - (decor.Width - origin[0] - native.Width)) / density,
                        Math.Max(0, bars.Bottom - (decor.Height - origin[1] - native.Height)) / density);
                }
                return new Thickness(bars.Left / density, bars.Top / density, bars.Right / density, bars.Bottom / density);
            }
#endif
            return Thickness.Zero;
        }
        private double HeaderHeight(double width) => host.Header is { IsVisible: true } header
            ? ((IView)header).Measure(width, double.PositiveInfinity).Height : 0;
        private double DockHeight(double width) => host.Dock.IsVisible && !host.KeyboardVisible
            ? ((IView)host.Dock).Measure(width, double.PositiveInfinity).Height : 0;
        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            var padding = SystemPadding();
            var width = Math.Max(0, widthConstraint - padding.HorizontalThickness);
            var top = HeaderHeight(width); var bottom = DockHeight(width);
            var body = ((IView)host.Body).Measure(width, Math.Max(0, heightConstraint - padding.VerticalThickness - top - bottom));
            return new Size(double.IsFinite(widthConstraint) ? widthConstraint : body.Width + padding.HorizontalThickness,
                double.IsFinite(heightConstraint) ? heightConstraint : padding.VerticalThickness + top + body.Height + bottom);
        }
        public override Size ArrangeChildren(Rect bounds)
        {
            var viewport = bounds.Size;
#if ANDROID
            // After IME dismissal MAUI may temporarily retain a height that includes the system navigation bar.
            // Clamp every non-reader arrangement to the native visible frame, not only while IME is open.
            if (host.Header is null && host.Handler?.PlatformView is global::Android.Views.View native &&
                Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView is { } decor)
            {
                using var frame = new global::Android.Graphics.Rect();
                decor.GetWindowVisibleDisplayFrame(frame);
                var origin = new int[2]; native.GetLocationOnScreen(origin);
                var density = native.Resources?.DisplayMetrics?.Density ?? 1;
                var available = (frame.Bottom - origin[1]) / density;
                if (available > 0) bounds.Height = Math.Min(bounds.Height, available);
            }
#endif
            var padding = SystemPadding();
            bounds = new Rect(bounds.X + padding.Left, bounds.Y + padding.Top,
                Math.Max(0, bounds.Width - padding.HorizontalThickness), Math.Max(0, bounds.Height - padding.VerticalThickness));
            var top = Math.Min(bounds.Height, HeaderHeight(bounds.Width));
            var bottom = Math.Min(Math.Max(0, bounds.Height - top), DockHeight(bounds.Width));
            if (host.Header is { IsVisible: true } header)
                ((IView)header).Arrange(new Rect(bounds.X, bounds.Y, bounds.Width, top));
            ((IView)host.Body).Arrange(new Rect(bounds.X, bounds.Y + top, bounds.Width, Math.Max(0, bounds.Height - top - bottom)));
            host.ApplyKeyboardDockVisibility();
            if (host.Dock.IsVisible && !host.KeyboardVisible)
                ((IView)host.Dock).Arrange(new Rect(bounds.X, bounds.Bottom - bottom, bounds.Width, bottom));
            return viewport;
        }
    }
}
