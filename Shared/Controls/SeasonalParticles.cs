using AlMithaq.Core.Logic;
namespace AlMithaq.Shared.Controls;

// Like the existing wird particles, but non-modal, silent, confined to the banner edges,
// and with a strictly bounded foreground lifetime. No bitmap frames or background jobs.
internal sealed class SeasonalParticles : GraphicsView, IDrawable
{
    private const double Duration = 4;
    private readonly System.Diagnostics.Stopwatch _clock = new();
    private IDispatcherTimer? _timer;
    private Window? _window;
    private AppSeason _pending, _season;
    private int _generation;
    private static readonly LinearGradientPaint[] Paints =
    [
        new() { StartColor = Color.FromArgb("#FFF2B5"), EndColor = Color.FromArgb("#AE772A"), StartPoint = new Point(.1, 0), EndPoint = new Point(1, 1) },
        new() { StartColor = Color.FromArgb("#93CFAC"), EndColor = Color.FromArgb("#17604D"), StartPoint = new Point(.1, 0), EndPoint = new Point(1, 1) },
        new() { StartColor = Color.FromArgb("#FFFFF5"), EndColor = Color.FromArgb("#CEB67F"), StartPoint = new Point(.1, 0), EndPoint = new Point(1, 1) }
    ];
    public SeasonalParticles()
    {
        Drawable = this; InputTransparent = true; IsVisible = false; ZIndex = 5;
        Loaded += (_, _) =>
        {
            DetachWindow(); _window = Window;
            if (_window is not null) _window.Stopped += OnStopped;
            if (_pending != AppSeason.None) { IsVisible = true; Schedule(); }
        };
        Unloaded += (_, _) =>
        {
            // The first native Home frame may reparent its cached content once.
            // Preserve only a not-yet-visible start; real navigation calls Stop first.
            var retry = _pending != AppSeason.None ? _pending : _clock.IsRunning && _clock.Elapsed.TotalSeconds < .3 ? _season : AppSeason.None;
            Stop("unloaded"); _pending = retry; DetachWindow();
        };
    }
    private void DetachWindow()
    {
        if (_window is not null) _window.Stopped -= OnStopped;
        _window = null;
    }
    private void OnStopped(object? sender, EventArgs e) => Stop("background");
    private static bool ReducedMotion()
    {
#if ANDROID
        return global::Android.Provider.Settings.Global.GetFloat(global::Android.App.Application.Context.ContentResolver, "animator_duration_scale", 1) == 0;
#elif IOS
        return UIKit.UIAccessibility.IsReduceMotionEnabled;
#else
        return false;
#endif
    }
    public void Play(AppSeason season)
    {
        Stop();
        if (season == AppSeason.None || ReducedMotion()) return;
        _pending = season; IsVisible = true;
        if (IsLoaded) Schedule();
    }
    private void Schedule()
    {
        var generation = _generation;
        // Let the first home frame and its branded launch cover finish before the effect.
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(220), () =>
        {
            if (generation != _generation || !IsLoaded || !IsVisible || _pending == AppSeason.None || _timer is not null) return;
            if (ReducedMotion()) { Stop("reduced motion"); return; }
            _season = _pending; _pending = AppSeason.None;
            _clock.Restart(); _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(33); _timer.Tick += Tick; _timer.Start();
#if ANDROID && DEBUG
            global::Android.Util.Log.Debug("SeasonalParticles", $"start {_season}; duration=4; inputTransparent={InputTransparent}");
#endif
        });
    }
    private void Tick(object? sender, EventArgs e)
    {
        if (_clock.Elapsed.TotalSeconds >= Duration) { Stop("completed"); return; }
        Invalidate();
    }
    public void Stop() => Stop("hidden");
    private void Stop(string reason)
    {
#if ANDROID && DEBUG
        if (_clock.IsRunning) global::Android.Util.Log.Debug("SeasonalParticles", $"stop {reason}; elapsed={_clock.Elapsed.TotalSeconds:F2}");
#endif
        _generation++; _pending = AppSeason.None;
        if (_timer is not null) { _timer.Stop(); _timer.Tick -= Tick; _timer = null; }
        _clock.Reset(); IsVisible = false;
    }
    public void Draw(ICanvas canvas, RectF rect)
    {
        var time = _clock.Elapsed.TotalSeconds;
        if (!_clock.IsRunning || time >= Duration || rect.Width <= 0) return;
        var balloons = _season is AppSeason.Fitr or AppSeason.Adha;
        var count = balloons ? 6 : 18;
        canvas.SaveState();
        canvas.ClipRectangle(rect.X, rect.Y - 6, rect.Width, rect.Height + 6);
        for (var index = 0; index < count; index++)
        {
            var delay = index / 2 * (balloons ? .22 : .075);
            var age = time - delay; if (age < 0) continue;
            var progress = Math.Clamp(age / 3.15, 0, 1);
            var side = index % 2; var lane = (index / 2) % 3;
            var edge = .025 + lane * .037;
            var x = (float)(rect.X + (side == 0 ? edge : 1 - edge) * rect.Width + Math.Sin(age * 2.6 + index) * 3);
            var y = (float)(rect.Bottom + 9 - progress * (rect.Height + 38));
            canvas.Alpha = (float)Math.Clamp(Math.Min(age / .18, 1) * Math.Min((Duration - time) / .7, 1), 0, 1);
            var size = balloons ? 6.5f + lane * .8f : 3.2f + index % 3;
            if (balloons)
            {
                var shape = new RectF(x - size, y - size * 1.3f, size * 2, size * 2.6f);
                canvas.SetFillPaint(Paints[index % 3], shape); canvas.FillEllipse(shape);
                canvas.FillColor = Colors.White.WithAlpha(.48f); canvas.FillEllipse(x - size * .53f, y - size * .85f, size * .35f, size * .78f);
                canvas.FillColor = Color.FromArgb("#B58A35");
                var knot = new PathF(); knot.MoveTo(x, y + size * 1.25f); knot.LineTo(x - 2, y + size * 1.6f); knot.LineTo(x + 2, y + size * 1.6f); knot.Close(); canvas.FillPath(knot);
                canvas.StrokeColor = Color.FromArgb("#B58A35").WithAlpha(.8f); canvas.StrokeSize = .6f;
                var cord = new PathF(); cord.MoveTo(x, y + size * 1.6f); cord.CurveTo(x - 4, y + 20, x + 5, y + 25, x, y + 31); canvas.DrawPath(cord);
            }
            else
            {
                canvas.SaveState(); canvas.Rotate((float)(age * 90 + index * 29), x, y);
                var shape = new RectF(x - size / 2, y - size, size, size * 1.8f);
                canvas.SetFillPaint(Paints[_season == AppSeason.Mawlid ? index % 2 * 2 : index % 3], shape);
                canvas.FillRoundedRectangle(shape, 1); canvas.RestoreState();
            }
        }
        canvas.RestoreState();
    }
}
