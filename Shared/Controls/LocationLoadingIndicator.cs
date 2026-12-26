namespace AlMithaq.Shared.Controls;

// Draw each frame directly: native view rotation can leave GraphicsView unchanged.
public sealed class LocationLoadingIndicator : GraphicsView, IDrawable
{
    private bool _running;
    private IDispatcherTimer? _timer;
    private readonly System.Diagnostics.Stopwatch _clock = new();
    public Color Color { get; set; } = Ui.Gold;
    public bool IsRunning
    {
        get => _running;
        set
        {
            _running = value;
            StopTimer();
            if (value) { _clock.Restart(); StartTimer(); }
            else _clock.Reset();
            Invalidate();
        }
    }
    public LocationLoadingIndicator()
    {
        Drawable = this;
        Loaded += (_, _) => { if (_running) StartTimer(); };
        Unloaded += (_, _) => IsRunning = false;
    }
    private void StartTimer()
    {
        if (!_running || Handler is null || _timer is not null) return;
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(33);
        _timer.Tick += OnFrame;
        _timer.Start();
    }
    private void OnFrame(object? sender, EventArgs e) => Invalidate();
    private void StopTimer()
    {
        if (_timer is null) return;
        _timer.Stop();
        _timer.Tick -= OnFrame;
        _timer = null;
    }
    public void Draw(ICanvas canvas, RectF bounds)
    {
        canvas.StrokeColor = Color;
        canvas.StrokeSize = 1.7f;
        canvas.StrokeLineCap = LineCap.Round;
        var size = Math.Min(bounds.Width, bounds.Height) - 4;
        var angle = (float)(_clock.Elapsed.TotalMilliseconds % 900 / 900 * 360);
        if (size > 0) canvas.DrawArc((bounds.Width-size)/2, (bounds.Height-size)/2, size, size, angle+20, angle+295, false, false);
    }
}