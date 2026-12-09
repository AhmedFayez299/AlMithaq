namespace AlMithaq.Core.Logic;

public sealed record ReminderPermissionState(bool NotificationsAllowed, bool ExactAlarmsAllowed, bool AdhanWanted, bool SalawatWanted)
{
    public bool Ready => NotificationsAllowed && ExactAlarmsAllowed;
    public bool HasSavedReminders => AdhanWanted || SalawatWanted;
    public bool NeedsAttention => HasSavedReminders && (!NotificationsAllowed || !ExactAlarmsAllowed);
}
