using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class CreditCardConfiguration : EntityConfiguration<CreditCard>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CreditCard> builder)
    {
        builder.HasOne<Account>().WithMany().HasForeignKey(card => card.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(card => card.AccountId).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
    }
}

public sealed class BillConfiguration : EntityConfiguration<Bill>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Bill> builder)
    {
        builder.HasOne<Account>().WithMany().HasForeignKey(bill => bill.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(bill => new { bill.AccountId, bill.ClosingDate });
    }
}

public sealed class InstallmentPurchaseConfiguration : EntityConfiguration<InstallmentPurchase>
{
    protected override void ConfigureEntity(EntityTypeBuilder<InstallmentPurchase> builder)
    {
        builder.Property(purchase => purchase.Description).HasMaxLength(Transaction.DescriptionMaxLength);
        builder.HasOne<Account>().WithMany()
            .HasForeignKey(purchase => purchase.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
