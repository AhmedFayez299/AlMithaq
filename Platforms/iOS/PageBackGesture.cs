#if IOS
using System.Runtime.CompilerServices;
namespace AlMithaq.Platforms.iOS;

internal static class PageBackGesture
{
    private static readonly ConditionalWeakTable<UIKit.UINavigationController, BackDelegate> Delegates = new();
    private static readonly ConditionalWeakTable<UIKit.UIView, UIKit.UIScreenEdgePanGestureRecognizer> ModalGestures = new();
    private sealed class BackDelegate(UIKit.UINavigationController navigation, ContentPage page) : UIKit.UIGestureRecognizerDelegate
    {
        public override bool ShouldBegin(UIKit.UIGestureRecognizer recognizer) =>
            page is not QuranPage && navigation.ViewControllers is { Length: > 1 } && navigation.PresentedViewController is null;
    }
    internal static void Attach(ContentPage page)
    {
        page.Loaded += (_, _) => page.Dispatcher.Dispatch(() => Configure(page));
        page.Appearing += (_, _) => page.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(150), () => Configure(page));
    }
    private static void Configure(ContentPage page)
    {
        // AppShell exclusively owns the main stack. Never overwrite its native delegate.
        if (page.Navigation.ModalStack.LastOrDefault() is not NavigationPage activeModal ||
            !ReferenceEquals(activeModal.CurrentPage, page)) return;
        UIKit.UINavigationController? navigation = null;
        if (page.Handler?.PlatformView is UIKit.UIView native)
        {
            UIKit.UIResponder? responder = native;
            while (responder is not null)
            {
                if (responder is UIKit.UIViewController owner)
                { navigation = owner as UIKit.UINavigationController ?? owner.NavigationController; if (navigation is not null) break; }
                responder = responder.NextResponder;
            }
        }
        if (navigation is null)
        {
            var controller = Platform.GetCurrentUIViewController();
            navigation = controller as UIKit.UINavigationController ?? controller?.NavigationController;
        }
        if (navigation is null) return;
        if (navigation.InteractivePopGestureRecognizer is { } back)
        {
            Delegates.Remove(navigation);
            var policy = new BackDelegate(navigation, page); Delegates.Add(navigation, policy);
            back.Delegate = policy;
            back.Enabled = page is not QuranPage && navigation.ViewControllers is { Length: > 1 };
        }
        // A presented NavigationPage has no previous native controller at its root.
        // Return to the presenting page by dismissing that modal through MAUI.
        if (navigation.View is { } existingView && ModalGestures.TryGetValue(existingView, out var existingGesture))
        {
            existingGesture.Enabled = navigation.ViewControllers is { Length: 1 };
            return;
        }
        if (page.Navigation.ModalStack.LastOrDefault() is not NavigationPage presented || presented.CurrentPage != page || navigation.ViewControllers is not { Length: 1 }) return;
        if (navigation.View is not { } view || ModalGestures.TryGetValue(view, out _)) return;
        var swipe = new UIKit.UIScreenEdgePanGestureRecognizer(gesture =>
        {
            if (gesture.State != UIKit.UIGestureRecognizerState.Ended || Math.Abs(gesture.TranslationInView(view).X) < 60) return;
            if (navigation.ViewControllers is not { Length: 1 }) return;
            if (page.Navigation.ModalStack.LastOrDefault() is NavigationPage modal && modal.CurrentPage == page)
                page.Dispatcher.Dispatch(async () => await page.Navigation.PopModalAsync(true));
        }) { Edges = UIKit.UIRectEdge.Left, CancelsTouchesInView = false };
        view.AddGestureRecognizer(swipe); ModalGestures.Add(view, swipe);
    }
}
#endif
