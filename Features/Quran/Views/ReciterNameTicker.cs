using AlMithaq.Shared.Controls;

namespace AlMithaq.Features.Quran.Views;

internal sealed class ReciterNameTicker : AbsoluteLayout
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(ReciterNameTicker), "",
        propertyChanged: (view, _, value) => ((ReciterNameTicker)view).SetName((string?)value ?? ""));

    private readonly Label _name = Ui.Label("", 14, true);
    private readonly System.Diagnostics.Stopwatch _clock = new();
    private IDispatcherTimer? _timer;
    private double _overflow;

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public ReciterNameTicker()
    {
        FlowDirection = FlowDirection.LeftToRight;
        IsClippedToBounds = true;
        HeightRequest = 28;
        // Keep physical right alignment independent of recycled RTL native views.
        _name.FlowDirection = FlowDirection.LeftToRight;
        _name.HorizontalTextAlignment = TextAlignment.End;
        _name.LineBreakMode = LineBreakMode.NoWrap;
        _name.VerticalTextAlignment = TextAlignment.Center;
        Add(_name);
        SizeChanged += (_, _) => LayoutName();
        Loaded += (_, _) => LayoutName();
        HandlerChanged += (_, _) => Dispatcher.Dispatch(LayoutName);
        Unloaded += (_, _) => ResetMotion();
    }

    private void SetName(string name)
    {
        ResetMotion();
        _name.Text = name;
        LayoutName();
    }

    private void ResetMotion()
    {
        _timer?.Stop();
        _clock.Reset();
        _name.TranslationX = 0;
    }

    private void LayoutName()
    {
        ResetMotion();
        if (Width <= 0 || _name.Handler is null) return;
        var natural = Math.Ceiling(_name.Measure(double.PositiveInfinity, Height).Width);
        var lineWidth = natural + 2;
        _overflow = Math.Max(0, natural - Width + 2);
        SetLayoutBounds((BindableObject)_name, new Rect(Width - lineWidth, 0, lineWidth, Height));
        _name.TranslationX = 0;
        _timer?.Stop();
        if (_overflow <= 2) return;
        if (_timer is null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(33);
            _timer.Tick += (_, _) => Step();
        }
        _clock.Restart();
        _timer.Start();
    }

    private void Step()
    {
        const double pause = 0.9;
        var travel = Math.Max(0.7, _overflow / 32);
        var phase = _clock.Elapsed.TotalSeconds % (2 * (pause + travel));
        var progress = phase <= pause + travel
            ? Math.Clamp((phase - pause) / travel, 0, 1)
            : 1 - Math.Clamp((phase - 2 * pause - travel) / travel, 0, 1);
        _name.TranslationX = _overflow * progress;
    }
}
