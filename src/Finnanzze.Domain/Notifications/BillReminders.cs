namespace Finnanzze.Domain.Notifications;

/// <summary>When to warn about a bill (D-109). A window, and not one day, so a job that missed a day still warns.</summary>
public static class BillReminders
{
    public const int DaysBefore = 3;

    public static IReadOnlyList<NotificationType> For(
        DateOnly closingDate, DateOnly dueDate, decimal total, decimal paid, DateOnly today)
    {
        var reminders = new List<NotificationType>();

        if (total <= 0)
        {
            return reminders;
        }

        // Until the day before: on the closing day the purchases already go to the next bill
        if (today >= closingDate.AddDays(-DaysBefore) && today < closingDate)
        {
            reminders.Add(NotificationType.BillClosing);
        }

        if (today >= dueDate.AddDays(-DaysBefore) && today <= dueDate && paid < total)
        {
            reminders.Add(NotificationType.BillDue);
        }

        return reminders;
    }
}
