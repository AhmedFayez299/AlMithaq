using AlMithaq.Core.Logic;
using AlMithaq.Shared.Controls;
using System.Text.Json;

namespace AlMithaq.Features.Quran.Views;

public sealed class MushafPageView : ContentView
{
    private readonly WebView _web = new() { Opacity = 0 };
    private readonly Grid _surface = new() { SafeAreaEdges = SafeAreaEdges.None };
    private readonly Label _message = Ui.Label("جارٍ فتح صفحة المصحف…", 14);
    private readonly ActivityIndicator _busy = new() { Color = Ui.Gold };
    private readonly Dictionary<int, string> _pages = [];
    private readonly Dictionary<int, Task<string?>> _loadingPages = [];
    private readonly VerticalStackLayout _overlay;
    internal static string PaperColor(int theme) => theme == 2 ? "#101f1c" : theme == 0 ? "#f0e5d0" : "#fffcf2";
    private int _request, _page, _requestedPage, _surah, _ayah, _theme;
    private bool _ready;
    private double _zoom = 1;
    public event EventHandler<int>? PageSwiped;
    public event EventHandler<double>? ZoomChanged;
    public event EventHandler? ChromeTapped;
    public event EventHandler<(int Surah, int Ayah, double Y)>? VerseTapped;
    public int PageNumber => _page;
    public event EventHandler? NativeViewportReady;
#if ANDROID
    internal global::Android.Views.View? NativeViewport => _web.Handler?.PlatformView as global::Android.Views.View;
#endif
    public MushafPageView()
    {
#if IOS
        _web.HandlerChanged += (_, _) => ConfigureViewport();
        _web.SizeChanged += async (_, _) =>
        {
            ConfigureViewport();
            if (!_ready) return;
            try { await EvaluateScriptAsync("(window.dispatchEvent(new Event('resize')), window.scrollTo(0,0), true)"); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        };
#endif
        var retry = Ui.AsyncButton("إعادة فتح الصفحة", () => ShowAsync(_requestedPage, _surah, _ayah), true);
        _overlay = Ui.Stack(_busy, _message, retry); _overlay.VerticalOptions = LayoutOptions.Center; _overlay.HorizontalOptions = LayoutOptions.Center;
        _surface.Add(_web); _surface.Add(_overlay); Content = _surface;
        _web.HandlerChanging+=(_,e)=>{if(e.OldHandler is not null){_ready=false;_page=0;}};
        _web.HandlerChanged += (_, _) =>
        {
            Paint(); NativeViewportReady?.Invoke(this, EventArgs.Empty);
#if ANDROID && DEBUG
            global::Android.Webkit.WebView.SetWebContentsDebuggingEnabled(true);
#endif
        };
        _web.Loaded += (_, _) => NativeViewportReady?.Invoke(this, EventArgs.Empty);
        _web.Navigating += (_, e) =>
        {
            if (Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) && uri.Scheme == "almithaq")
            {
                e.Cancel = true; var parts = uri.AbsolutePath.Trim('/').Split('/');
                if (!_ready) return;
                if (uri.Host == "page") PageSwiped?.Invoke(this, uri.AbsolutePath == "/next" ? 1 : -1);
                if (uri.Host == "chrome") ChromeTapped?.Invoke(this, EventArgs.Empty);
                if (uri.Host == "zoom" && double.TryParse(uri.AbsolutePath.Trim('/'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var zoom)) { _zoom = Math.Clamp(zoom, 1, 3.5); ZoomChanged?.Invoke(this, _zoom); }
                if (uri.Host == "verse" && parts.Length == 2 && int.TryParse(parts[0], out var s) && int.TryParse(parts[1], out var a) && s is >= 1 and <= 114 && a is >= 1 and <= 286)
                    VerseTapped?.Invoke(this, (s, a, double.TryParse(uri.Fragment.TrimStart('#'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) ? Math.Clamp(y, 0, 1) : .5));
            }
            else if (!(e.Url.StartsWith("about:", StringComparison.OrdinalIgnoreCase) || e.Url.StartsWith("file:", StringComparison.OrdinalIgnoreCase) || e.Url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))) e.Cancel = true;
        };
        _web.Navigated += async (_, e) =>
        {
            if (e.Result != WebNavigationResult.Success) return;
            try
            {
                var number = await EvaluateScriptAsync("window.mushafPageNumber||0");
                if (!int.TryParse(number.Trim('"'), out var page) || page != _requestedPage) return;
                _ready = true; _page = page;
                await SetZoomAsync(_zoom); await HighlightAsync(_surah, _ayah);
                _overlay.IsVisible = false; _busy.IsRunning = false; _web.Opacity = 1; _ = WarmNeighborsAsync(_page,_request);
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        };
        Paint();
    }
#if IOS
    private void ConfigureViewport()
    {
        if (_web.Handler?.PlatformView is not WebKit.WKWebView native) return;
        if (_surface.Handler?.PlatformView is UIKit.UIView surface && surface.Window is { } window)
        {
            var bounds = surface.ConvertRectToView(surface.Bounds, window);
            var top = Math.Max(0, (double)(window.SafeAreaInsets.Top - bounds.Top));
            var bottom = Math.Max(0, (double)(bounds.Bottom - (window.Bounds.Height - window.SafeAreaInsets.Bottom)));
            if (Math.Abs(_surface.Padding.Top - top) > .5 || Math.Abs(_surface.Padding.Bottom - bottom) > .5)
                _surface.Padding = new Thickness(0, top, 0, bottom);
        }
        native.ScrollView.ContentInsetAdjustmentBehavior = UIKit.UIScrollViewContentInsetAdjustmentBehavior.Never;
        native.ScrollView.ContentInset = UIKit.UIEdgeInsets.Zero;
        native.ScrollView.ScrollIndicatorInsets = UIKit.UIEdgeInsets.Zero;
        native.ScrollView.ScrollEnabled = false;
        native.ScrollView.Bounces = false;
        native.ScrollView.SetContentOffset(CoreGraphics.CGPoint.Empty, false);
    }
    private async Task<string> EvaluateScriptAsync(string script)
    {
        if (_web.Handler?.PlatformView is not WebKit.WKWebView native) return "";
        // WebKit returns a native value; request a string even for commands returning undefined.
        var result = await native.EvaluateJavaScriptAsync("String(" + script + ")");
        return result?.ToString() ?? "";
    }
#else
    private Task<string> EvaluateScriptAsync(string script) => _web.EvaluateJavaScriptAsync(script);
#endif

    private void Paint()
    {
        var color = Color.FromArgb(PaperColor(_theme));
        BackgroundColor = _surface.BackgroundColor = _web.BackgroundColor = color;
        _message.TextColor = _theme == 2 ? Color.FromArgb("#ECE8DA") : Ui.Ink;
#if ANDROID
        if (_web.Handler?.PlatformView is global::Android.Webkit.WebView native)
            native.SetBackgroundColor(global::Android.Graphics.Color.ParseColor(PaperColor(_theme)));
#endif
    }
    private Task<string?> PageAsync(int page)
    {
        if(page is <1 or >604)return Task.FromResult<string?>(null);
        if(_pages.TryGetValue(page,out var cached))return Task.FromResult<string?>(cached);
        if(_loadingPages.TryGetValue(page,out var loading))return loading;
        return _loadingPages[page]=LoadPageAsync(page);
    }
    private async Task<string?> LoadPageAsync(int page)
    {
        try { return await PreparePageAsync(page); }
        finally { _loadingPages.Remove(page); }
    }
    private async Task<string?> PreparePageAsync(int page)
    {
        if (page is < 1 or > 604) return null;
        if (_pages.TryGetValue(page, out var cached)) return cached;
        await using var asset = await FileSystem.OpenAppPackageFileAsync($"mushaf/groups/{MushafPageArchive.GroupStart(page):000}.bin.br");
        var prepared = await Task.Run(() => MushafMarkup.PrepareSvg(MushafPageArchive.Read(asset, page), page));
        if (PageHeading?.Invoke(page) is { } heading)
        {
            var surah = System.Net.WebUtility.HtmlEncode(heading.Surah);
            var partition = System.Net.WebUtility.HtmlEncode(heading.Partition);
            prepared = $"<header class='folio-heading'><span>{surah}</span><span>{partition}</span></header>{prepared}<footer class='folio-number'>{page}</footer>";
        }
        _pages[page] = prepared;
        foreach (var old in _pages.Keys.Where(p => Math.Abs(p - _requestedPage) > 2).ToArray()) _pages.Remove(old);
        return prepared;
    }
    public Func<int, (string Surah, string Partition)>? PageHeading { get; set; }
    private int _frameStyle;
    public async Task SetFrameStyleAsync(int style)
    {
        _frameStyle = Math.Clamp(style, 0, 3);
        if (_ready) await EvaluateScriptAsync($"document.body.dataset.frame='{_frameStyle}'");
    }
    public async Task ShowAsync(int page, int surah = 0, int ayah = 0)
    {
        if (page is < 1 or > 604) return;
        _requestedPage = page; _surah = surah; _ayah = ayah;
        if (_page == page && _ready) { await HighlightAsync(surah, ayah); return; }
        var request = ++_request;
        if (!_ready) { _overlay.IsVisible = true; _busy.IsRunning = true; _web.Opacity = 0; _message.Text = $"جارٍ فتح صفحة {page}…"; }
        try
        {
            // Install a complete deck. A quick second swipe must not depend on a
            // best-effort warm-up arriving after the next touch gesture.
            var leaves=await Task.WhenAll(PageAsync(page),PageAsync(page-1),PageAsync(page+1));

            if (request != _request) return;
            if (_ready)
            {
                var arguments = string.Join(",", page.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    JsonSerializer.Serialize(leaves[0]), JsonSerializer.Serialize(leaves[1]), JsonSerializer.Serialize(leaves[2]),
                    _zoom.ToString(System.Globalization.CultureInfo.InvariantCulture), _theme.ToString());
                await EvaluateScriptAsync("window.installPages(" + arguments + ")");
                if (request != _request) return;
                _page = page; await HighlightAsync(surah, ayah);
            }
            else
            {
                _web.Source = new HtmlWebViewSource { Html = MushafMarkup.BuildDocument(page, leaves[0]!, leaves[1], leaves[2], _theme, _frameStyle) };
                // Inline HTML can finish before the platform delivers a Navigated event.
                // Check the document itself, and abandon checks when a newer page is requested.
                for (var attempt = 0; attempt < 100 && request == _request && !_ready; attempt++)
                {
                    await Task.Delay(100);
                    if (request != _request) return;
                    if (_web.Handler is null) continue;
                    try
                    {
                        var loaded = await EvaluateScriptAsync("String(document.readyState === 'complete' && window.mushafPageNumber || 0)");
                        if (!int.TryParse(loaded?.Trim('"'), out var loadedPage) || loadedPage != page) continue;
                        _ready = true; _page = page;
                        await SetZoomAsync(_zoom); await HighlightAsync(_surah, _ayah);
                        if (request != _request) return;
                        _overlay.IsVisible = false; _busy.IsRunning = false; _web.Opacity = 1; _ = WarmNeighborsAsync(_page,_request);
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
                }
                if (request == _request && !_ready)
                {
                    _message.Text = "تعذر عرض صفحة المصحف. اضغط إعادة فتح الصفحة.";
                    _busy.IsRunning = false;
                }
            }
            if(_ready)_ = WarmNeighborsAsync(page,request);
        }
        catch (Exception ex)
        {
            if (request != _request) return;
            if (_ready) try { await EvaluateScriptAsync("window.cancelTurn()"); } catch { }
            _message.Text = "تعذر فتح الصفحة. اضغط إعادة المحاولة."; _overlay.IsVisible = true; _busy.IsRunning = false;
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
    private async Task WarmNeighborsAsync(int page,int request)
    {
        try{var adjacent=await Task.WhenAll(PageAsync(page-1),PageAsync(page+1));if(request!=_request||!_ready||_page!=page)return;await EvaluateScriptAsync("window.installNeighbors("+JsonSerializer.Serialize(adjacent[0])+","+JsonSerializer.Serialize(adjacent[1])+")");}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
    }
    public async Task HighlightAsync(int surah, int ayah)
    {
        _surah = surah; _ayah = ayah;
        if (_ready) try { await EvaluateScriptAsync($"window.markAyah({surah},{ayah})"); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }
    public void CancelPending()
    {
        if (_ready) _ = CancelGestureAsync();
                ++_request; _requestedPage=_page; if(!_ready)_web.Opacity=0;
    }
    private async Task CancelGestureAsync()
    {
        try { await EvaluateScriptAsync("window.cancelTurn()"); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }
    public async Task SetZoomAsync(double zoom)
    {
        _zoom = Math.Clamp(zoom, 1, 3.5);
        if (_ready) try { await EvaluateScriptAsync($"window.setZoom({_zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)})"); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }
    public async Task SetThemeAsync(int theme)
    {
        _theme = Math.Clamp(theme, 0, 2); Paint();
        if (_ready) try { await EvaluateScriptAsync($"window.setPalette({_theme})"); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }
}
