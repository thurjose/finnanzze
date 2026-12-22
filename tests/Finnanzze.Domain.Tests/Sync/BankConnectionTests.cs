using AwesomeAssertions;
using Finnanzze.Domain.Sync;
using Xunit;

namespace Finnanzze.Domain.Tests.Sync;

public class BankConnectionTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly DateOnly Expiry = new(2027, 12, 22);
    private static readonly DateOnly HistoryFrom = new(2025, 12, 22);

    [Fact]
    public void Create_TrimsTheNameAndTheItemId()
    {
        var connection = BankConnection.Create(UserId, " Inter ", " item-1 ", Expiry, HistoryFrom).Value;

        connection.Name.Should().Be("Inter");
        connection.ItemId.Should().Be("item-1");
        connection.ConsentExpiresOn.Should().Be(Expiry);
        connection.HistoryFrom.Should().Be(HistoryFrom);
        connection.LastSyncedAt.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("item 1")]
    public void Create_RejectsAnInvalidItemId(string itemId) =>
        BankConnection.Create(UserId, "Inter", itemId, Expiry, HistoryFrom).Error.Should().Be(SyncErrors.InvalidItemId);

    [Fact]
    public void Create_RejectsAnEmptyName() =>
        BankConnection.Create(UserId, " ", "item-1", Expiry, HistoryFrom).Error.Should().Be(SyncErrors.InvalidName);

    [Fact]
    public void Update_RejectsAnExpiryBeforeTheHistory()
    {
        var connection = BankConnection.Create(UserId, "Inter", "item-1", Expiry, HistoryFrom).Value;

        connection.Update("Inter", HistoryFrom.AddDays(-1)).Should().Be(SyncErrors.InvalidConsentExpiry);
        connection.ConsentExpiresOn.Should().Be(Expiry);
    }

    [Fact]
    public void RecordSuccess_ClearsTheLastError()
    {
        var connection = BankConnection.Create(UserId, "Inter", "item-1", Expiry, HistoryFrom).Value;
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        connection.RecordFailure("ITEM_NOT_FOUND");

        connection.RecordSuccess("UPDATED", now.AddHours(-3), now);

        connection.Status.Should().Be("UPDATED");
        connection.PluggyUpdatedAt.Should().Be(now.AddHours(-3));
        connection.LastSyncedAt.Should().Be(now);
        connection.LastError.Should().BeNull();
    }

    [Fact]
    public void ChangeItem_PointsAtTheNewItemAndForgetsTheLastError()
    {
        var connection = BankConnection.Create(UserId, "Inter", "item-1", Expiry, HistoryFrom).Value;
        connection.RecordFailure("ITEM_NOT_FOUND");

        connection.ChangeItem(" item-2 ", Expiry.AddYears(1)).Should().BeNull();

        connection.ItemId.Should().Be("item-2");
        connection.ConsentExpiresOn.Should().Be(Expiry.AddYears(1));
        connection.LastError.Should().BeNull();
    }

    [Fact]
    public void ChangeItem_RejectsAnInvalidItemId()
    {
        var connection = BankConnection.Create(UserId, "Inter", "item-1", Expiry, HistoryFrom).Value;

        connection.ChangeItem("item 2", Expiry).Should().Be(SyncErrors.InvalidItemId);
        connection.ItemId.Should().Be("item-1");
    }
}
