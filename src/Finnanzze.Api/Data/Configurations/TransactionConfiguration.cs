using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class TransactionConfiguration : EntityConfiguration<Transaction>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Transaction> builder)
    {
        builder.Property(transaction => transaction.Description).HasMaxLength(Transaction.DescriptionMaxLength);
        builder.Property(transaction => transaction.ExternalId).HasMaxLength(Transaction.ExternalIdMaxLength);
        builder.Property(transaction => transaction.CounterpartDocument).HasMaxLength(Transaction.DocumentMaxLength);
        builder.Property(transaction => transaction.ExternalCategoryId).HasMaxLength(Transaction.ExternalCategoryIdMaxLength);

        builder.HasOne<Account>().WithMany()
            .HasForeignKey(transaction => transaction.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>().WithMany()
            .HasForeignKey(transaction => transaction.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Bill>().WithMany()
            .HasForeignKey(transaction => transaction.BillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<InstallmentPurchase>().WithMany()
            .HasForeignKey(transaction => transaction.InstallmentPurchaseId)
            .OnDelete(DeleteBehavior.Restrict);

        // The most common query: the transactions of a user in a month
        builder.HasIndex(transaction => new { transaction.UserId, transaction.Date });

        // The import finds a transaction by its Pluggy id (D-061). A deleted one keeps its row, so the next
        // sync knows it and does not bring it back.
        builder.HasIndex(transaction => new { transaction.AccountId, transaction.ExternalId })
            .IsUnique()
            .HasFilter("\"ExternalId\" IS NOT NULL");
    }
}
