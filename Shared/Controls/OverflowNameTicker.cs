namespace AlMithaq.Shared.Controls;

// Same back-and-forth motion as ReciterNameTicker. Only animate an overflowing,
// visible home name; never run a motion timer on another page or in the background.
internal sealed class OverflowNameTicker : AbsoluteLayout
{
    private readonly Label _name = Ui.Label("", 10, true);
    private readonly Label _measure = Ui.Label("", 10, true);
    private readonly System.Diagnostics.Stopwatch _clock = new();
    private IDispatcherTimer? _timer;
    private Window? _window;
    private double _overflow;
    private int _cyclesCompleted;
    private bool _finished;
    private bool _active, _loaded, _foreground = true;
    public string Text
    {
        get => _name.Text ?? "";
        set
        {
            if (_name.Text == value) return;
            ResetMotion(); _cyclesCompleted = 0; _finished = false;
            _name.Text = _measure.Text = value;
            ToolTipProperties.SetText(this, value);
            LayoutName();
        }
    }
    public Color TextColor { get => _name.TextColor; set => _name.TextColor = value; }
    public double FontSize
    {
        get => _name.FontSize;
        set { if (_name.FontSize == value) return; _name.FontSize = _measure.FontSize = value; LayoutName(); }
    }
    public bool IsActive
    {
        get => _active;
        set
        {
            if (_active == value) return;
            _active = value;
            if (value) { _cyclesCompleted = 0; _finished = false; }
            LayoutName();
        }
    }
    public OverflowNameTicker()
    {
        FlowDirection = FlowDirection.LeftToRight; IsClippedToBounds = true; HeightRequest = 28;
        _name.FlowDirection = FlowDirection.LeftToRight;
        _name.HorizontalTextAlignment = TextAlignment.End;
        _name.LineBreakMode = LineBreakMode.NoWrap;
        _name.VerticalTextAlignment = TextAlignment.Center;
        _name.HeightRequest = 28;
        _measure.HeightRequest = 28; _measure.Opacity = 0; _measure.InputTransparent = true;
        _measure.FlowDirection = FlowDirection.LeftToRight; _measure.LineBreakMode = LineBreakMode.NoWrap;
        AutomationProperties.SetIsInAccessibleTree(_measure, false);
        SetLayoutBounds((BindableObject)_measure, new Rect(0, 0, 0, 0)); Add(_measure); Add(_name);
        SizeChanged += (_, _) => LayoutName();
        HandlerChanged += (_, _) => Dispatcher.Dispatch(LayoutName);
        Loaded += (_, _) =>
        {
            _loaded = true;
            DetachWindow(); _window = Window;
            if (_window is not null) { _window.Stopped += OnWindowStopped; _window.Resumed += OnWindowResumed; }
            LayoutName();
        };
        Unloaded += (_, _) => { _loaded = false; ResetMotion(); DetachWindow(); };
    }
    private void DetachWindow()
    {
        if (_window is not null) { _window.Stopped -= OnWindowStopped; _window.Resumed -= OnWindowResumed; }
        _window = null;
    }
    private void OnWindowStopped(object? sender, EventArgs e) { _foreground = false; ResetMotion(); }
    private void OnWindowResumed(object? sender, EventArgs e) { _foreground = true; LayoutName(); }
    private void ResetMotion() { _timer?.Stop(); _clock.Reset(); _name.TranslationX = 0; }
    private void LayoutName()
    {
        ResetMotion();
        if (Width <= 0 || Height <= 0 || _name.Handler is null || _measure.Handler is null) return;
        // Measuring a displayed native label after reattachment can shrink its text layout
        // without another arrange, lifting the baseline. Measure an invisible twin instead.
        var natural = Math.Ceiling(_measure.Measure(double.PositiveInfinity, 28).Width);
        var lineWidth = natural + 2;
        _overflow = Math.Max(0, lineWidth - Width);
        SetLayoutBounds((BindableObject)_name, new Rect(Width - lineWidth, 0, lineWidth, Height));
        if (_overflow <= 2 || _finished || !_active || !_loaded || !_foreground || string.IsNullOrWhiteSpace(Text)) return;
        if (_timer is null)
        {
            _timer = Dispatcher.CreateTimer(); _timer.Interval = TimeSpan.FromMilliseconds(33);
            _timer.Tick += (_, _) => Step();
        }
#if ANDROID && DEBUG
        global::Android.Util.Log.Debug("RegionTicker", $"start: cycle={2 * (.9 + Math.Max(.7, _overflow / 32)):F3}; completed={_cyclesCompleted}");
#endif
        _clock.Restart(); _timer.Start();
    }
    private void Step()
    {
        if (!_active || !_loaded || !_foreground) { ResetMotion(); return; }
        const double pause = .9;
        var travel = Math.Max(.7, _overflow / 32);
        var cycle = 2 * (pause + travel);
        var elapsed = _clock.Elapsed.TotalSeconds;
        if (elapsed >= cycle)
        {
            _cyclesCompleted = Math.Min(3, _cyclesCompleted + (int)(elapsed / cycle));
            if (_cyclesCompleted >= 3)
            {
                _finished = true; ResetMotion();
#if ANDROID && DEBUG
                global::Android.Util.Log.Debug("RegionTicker", "completed: 3; stopped at beginning");
#endif
                return;
            }
            _clock.Restart(); elapsed = 0;
        }
        var phase = elapsed;
        var progress = phase <= pause + travel
            ? Math.Clamp((phase - pause) / travel, 0, 1)
            : 1 - Math.Clamp((phase - 2 * pause - travel) / travel, 0, 1);
        _name.TranslationX = _overflow * progress;
    }
}
