using AwesomeAssertions;
using Finnanzze.Domain.Notifications;
using Xunit;

namespace Finnanzze.Domain.Tests.Notifications;

public class NotificationTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid BillId = Guid.CreateVersion7();

    [Fact]
    public void ForBill_UsesAKeyThatIsTheSameForTheSameBillAndType()
    {
        var first = Notification.ForBill(UserId, NotificationType.BillClosing, BillId, "Card", 100m, new(2026, 12, 25));
        var again = Notification.ForBill(UserId, NotificationType.BillClosing, BillId, "Card", 120m, new(2026, 12, 25));
        var due = Notification.ForBill(UserId, NotificationType.BillDue, BillId, "Card", 100m, new(2027, 1, 5));

        first.Key.Should().Be(again.Key);
        due.Key.Should().NotBe(first.Key);
        first.Topic.Should().Be(NotificationTopic.Bills);
    }

    [Fact]
    public void MarkAsRead_KeepsTheFirstTime()
    {
        var notification = Notification.ForNewDevice(UserId, "Safari no iPhone");
        var first = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

        notification.MarkAsRead(first);
        notification.MarkAsRead(first.AddHours(1));

        notification.ReadAt.Should().Be(first);
        notification.Topic.Should().Be(NotificationTopic.NewDevice);
    }
}
