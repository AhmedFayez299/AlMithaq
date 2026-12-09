namespace AlMithaq.Shared.Controls;

// Keep the off-state track visible against the ivory card on both mobile platforms.
public sealed class ReminderToggle : Switch
{
    private bool _subscribed;
    public ReminderToggle()
    {
        Loaded += (_,_) => { Subscribe(); ApplyPalette(); };
        Unloaded += (_,_) => Unsubscribe();
    }
    private void Subscribe() { if (_subscribed) return; AppAppearance.Changed += ApplyPalette; _subscribed = true; }
    private void Unsubscribe() { if (!_subscribed) return; AppAppearance.Changed -= ApplyPalette; _subscribed = false; }
    protected override void OnHandlerChanging(HandlerChangingEventArgs args)
    {
        if (args.NewHandler is null) Unsubscribe();
        base.OnHandlerChanging(args);
    }
    protected override void OnHandlerChanged() { base.OnHandlerChanged(); ApplyPalette(); }
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsToggled) && Handler is not null) Dispatcher.Dispatch(ApplyPalette);
    }
    private void ApplyPalette()=>TogglePalette.Apply(this);
}
