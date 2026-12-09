using global::AndroidX.Core.View;
using NativeView = global::Android.Views.View;
using NativeColor = global::Android.Graphics.Color;
using ColorDrawable = global::Android.Graphics.Drawables.ColorDrawable;

namespace AlMithaq.Platforms.Android;

public static class ReaderPresentation
{
    private static NativeView? _decor;
    private static NativeView? _page;
    private static ColorDrawable? _topFill;
    private static global::Android.Views.ViewTreeObserver? _layoutObserver;
    private static int _fillHeight = -1, _fillWidth = -1;
    private static readonly int[] DecorOrigin = new int[2];
    private static readonly int[] PageOrigin = new int[2];
    public static bool IsImmersive { get; private set; }

    public static void SetImmersive(bool immersive, string? paper = null, NativeView? page = null)
    {
        IsImmersive = immersive;
        var window = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window;
        if (!immersive) ClearFill();
        if (window?.DecorView is not { } decor) return;
        // MAUI owns the page layout. Keep Android from resizing the cached viewport.
        WindowCompat.SetDecorFitsSystemWindows(window, false);
        var controller = WindowCompat.GetInsetsController(window, decor);
        if (controller is null) return;
        if (immersive)
        {
            controller.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
            controller.Hide(WindowInsetsCompat.Type.SystemBars());
            if (paper is not null && page is not null)
            {
                if (!ReferenceEquals(_page, page) || !ReferenceEquals(_decor, decor))
                {
                    ClearFill();
                    _page = page;
                    _decor = decor;
                    _page.LayoutChange += OnLayoutChanged;
                    _decor.LayoutChange += OnLayoutChanged;
                    // Ancestors can move the cached reader without changing its local bounds.
                    _layoutObserver = decor.ViewTreeObserver;
                    if (_layoutObserver is not null) _layoutObserver.GlobalLayout += OnGlobalLayout;
                }
                if (_topFill is null)
                {
                    _topFill = new ColorDrawable(NativeColor.ParseColor(paper));
                    decor.Overlay?.Add(_topFill);
                }
                else _topFill.Color = NativeColor.ParseColor(paper);
                UpdateFill();
                decor.Post(UpdateFill);
            }
        }
        else controller.Show(WindowInsetsCompat.Type.SystemBars());
    }

    private static void OnLayoutChanged(object? sender, NativeView.LayoutChangeEventArgs e) => UpdateFill();
    private static void OnGlobalLayout(object? sender, EventArgs e) => UpdateFill();

    private static void UpdateFill()
    {
        if (!IsImmersive || _decor is null || _page is null || _topFill is null || _page.Handle == IntPtr.Zero || _decor.Handle == IntPtr.Zero) return;
        _decor.GetLocationOnScreen(DecorOrigin);
        _page.GetLocationOnScreen(PageOrigin);
        var height = _page.IsShown && _page.Width > 0 ? Math.Clamp(PageOrigin[1] - DecorOrigin[1], 0, _decor.Height) : 0;
        if (height != _fillHeight || _decor.Width != _fillWidth)
        {
            _fillHeight = height; _fillWidth = _decor.Width;
            _topFill.SetBounds(0, 0, _fillWidth, _fillHeight);
        }
    }

    private static void ClearFill()
    {
        if (_layoutObserver?.IsAlive == true) _layoutObserver.GlobalLayout -= OnGlobalLayout;
        _layoutObserver = null; _fillHeight = _fillWidth = -1;
        if (_page is not null) _page.LayoutChange -= OnLayoutChanged;
        if (_decor is not null)
        {
            _decor.LayoutChange -= OnLayoutChanged;
            if (_topFill is not null) _decor.Overlay?.Remove(_topFill);
        }
        _topFill?.Dispose();
        _topFill = null;
        _page = null;
        _decor = null;
    }
}
