using Finnanzze.Domain.Accounts;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class AccountConfiguration : EntityConfiguration<Account>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Account> builder)
    {
        builder.Property(account => account.Name).HasMaxLength(Account.NameMaxLength);
        builder.Property(account => account.CurrencyCode).HasMaxLength(Account.CurrencyCodeLength);
        builder.HasIndex(account => account.UserId);
    }
}
