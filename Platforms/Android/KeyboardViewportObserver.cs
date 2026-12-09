using Android.Views;
using AndroidX.Core.View;
using NativeView = Android.Views.View;
using MauiLayout = Microsoft.Maui.Controls.Layout;

namespace AlMithaq.Platforms.Android;

// Observe the native root without replacing MAUI's window-insets listener.
internal static class KeyboardViewportObserver
{
    internal static void Attach(MauiLayout host, Action<bool> changed)
    {
        Listener? listener = null;
        void Disconnect() { listener?.Stop(); listener = null; }
        void Connect()
        {
            Disconnect();
            if (!host.IsLoaded || host.Handler?.PlatformView is not NativeView native || native.RootView is not { } root) return;
            listener = new Listener(host, root, changed);
            root.ViewTreeObserver?.AddOnGlobalLayoutListener(listener);
            listener.OnGlobalLayout();
        }
        host.Loaded += (_, _) => Connect();
        host.Unloaded += (_, _) => { Disconnect(); changed(false); };
        host.HandlerChanged += (_, _) => { if (host.IsLoaded) Connect(); };
    }

    private sealed class Listener(MauiLayout host, NativeView root, Action<bool> changed)
        : Java.Lang.Object, ViewTreeObserver.IOnGlobalLayoutListener
    {
        private readonly WeakReference<MauiLayout> _host = new(host);
        private readonly global::Android.Graphics.Rect _frame = new();
        private bool _stopped, _queued, _visible;
        private (bool Visible, int Bottom, int Height)? _last;

        public void OnGlobalLayout()
        {
            if (_stopped || !_host.TryGetTarget(out var target) || !target.IsLoaded) return;
            root.GetWindowVisibleDisplayFrame(_frame);
            var insets = ViewCompat.GetRootWindowInsets(root);
            _visible = insets?.IsVisible(WindowInsetsCompat.Type.Ime()) ?? false;
            var state = (_visible, _frame.Bottom, root.Height);
            if (_last == state) return;
            _last = state;
            if (_queued) return;
            _queued = true;
            target.Dispatcher.Dispatch(() =>
            {
                _queued = false;
                if (_stopped || !_host.TryGetTarget(out var current) || !current.IsLoaded) return;
                changed(_visible);
                // Invalidate the complete parent chain, including cached page wrappers.
                for (Element? element = current; element is not null; element = element.Parent)
                    if (element is MauiLayout layout) layout.InvalidateMeasure();
                if (current.Handler?.PlatformView is NativeView native)
                {
                    native.RequestLayout();
                    for (var parent = native.Parent; parent is NativeView view; parent = view.Parent)
                        view.RequestLayout();
                }
                root.RequestApplyInsets();
                root.RequestLayout();
            });
        }
        internal void Stop()
        {
            if (_stopped) return;
            _stopped = true;
            if (root.ViewTreeObserver is { IsAlive: true } observer) observer.RemoveOnGlobalLayoutListener(this);
            _frame.Dispose();
            Dispose();
        }
    }
}
