namespace AlMithaq.Core.Logic;

// "Later" lasts for this foreground session, never for the rest of the calendar day.
// The persisted assignment, rather than a persisted "shown" flag, determines whether to remind again.
public sealed class DailyWirdPromptGate
{
    private bool _open;
    private (long Session, DateOnly Today, int Start, int Count, DateOnly? Assigned)? _shown;

    public bool TryBegin(DailyWird? plan, DateOnly today, long session, bool enabled = true)
    {
        if (!enabled || _open || plan?.IsValid != true || !plan.IsOverdue(today)) return false;
        var key = (session, today, plan.StartPage, plan.PagesPerDay, plan.AssignedOn);
        if (_shown == key) return false;
        _shown = key; _open = true; return true;
    }

    public void End() => _open = false;
}
