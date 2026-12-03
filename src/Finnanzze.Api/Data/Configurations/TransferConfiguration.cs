using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class TransferConfiguration : EntityConfiguration<Transfer>
{
    private const string OnlyActive = "\"DeletedAt\" IS NULL";

    protected override void ConfigureEntity(EntityTypeBuilder<Transfer> builder)
    {
        builder.HasOne<Transaction>().WithMany()
            .HasForeignKey(transfer => transfer.OutgoingTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Transaction>().WithMany()
            .HasForeignKey(transfer => transfer.IncomingTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Bill>().WithMany()
            .HasForeignKey(transfer => transfer.PaidBillId)
            .OnDelete(DeleteBehavior.Restrict);

        // A transaction belongs to one active transfer at most; an undone transfer does not block a new one
        builder.HasIndex(transfer => transfer.OutgoingTransactionId).IsUnique().HasFilter(OnlyActive);
        builder.HasIndex(transfer => transfer.IncomingTransactionId).IsUnique().HasFilter(OnlyActive);
    }
}
