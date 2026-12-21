using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finnanzze.Api.Data.Configurations;

public sealed class BankConnectionConfiguration : EntityConfiguration<BankConnection>
{
    public const int StatusMaxLength = 40;

    protected override void ConfigureEntity(EntityTypeBuilder<BankConnection> builder)
    {
        builder.Property(connection => connection.Name).HasMaxLength(BankConnection.NameMaxLength);
        builder.Property(connection => connection.ItemId).HasMaxLength(BankConnection.ItemIdMaxLength);
        builder.Property(connection => connection.Status).HasMaxLength(StatusMaxLength);
        builder.Property(connection => connection.LastError).HasMaxLength(StatusMaxLength);

        // The same item twice would import every transaction twice. A removed connection can be added again.
        builder.HasIndex(connection => new { connection.UserId, connection.ItemId })
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");
    }
}

public sealed class ExternalAccountConfiguration : EntityConfiguration<ExternalAccount>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExternalAccount> builder)
    {
        builder.Property(account => account.ExternalId).HasMaxLength(ExternalAccount.ExternalIdMaxLength);
        builder.Property(account => account.Name).HasMaxLength(ExternalAccount.NameMaxLength);
        builder.Property(account => account.NumberEnd).HasMaxLength(4);
        builder.Property(account => account.CurrencyCode).HasMaxLength(Account.CurrencyCodeLength);

        builder.HasOne<BankConnection>().WithMany()
            .HasForeignKey(account => account.ConnectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>().WithMany()
            .HasForeignKey(account => account.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(account => new { account.ConnectionId, account.ExternalId })
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");
    }
}

public sealed class SyncRunConfiguration : EntityConfiguration<SyncRun>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SyncRun> builder)
    {
        builder.Property(run => run.ErrorCode).HasMaxLength(SyncRun.ErrorCodeMaxLength);
        builder.HasOne<BankConnection>().WithMany()
            .HasForeignKey(run => run.ConnectionId)
            .OnDelete(DeleteBehavior.Restrict);

        // The history shows the latest runs of one connection
        builder.HasIndex(run => new { run.ConnectionId, run.StartedAt });
    }
}

public sealed class PluggySettingsConfiguration : EntityConfiguration<PluggySettings>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PluggySettings> builder) =>
        builder.HasIndex(settings => settings.UserId).IsUnique();
}

public sealed class DismissedTransferConfiguration : EntityConfiguration<DismissedTransfer>
{
    protected override void ConfigureEntity(EntityTypeBuilder<DismissedTransfer> builder)
    {
        builder.HasOne<Transaction>().WithMany().HasForeignKey(pair => pair.OutgoingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Transaction>().WithMany().HasForeignKey(pair => pair.IncomingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(pair => new { pair.OutgoingId, pair.IncomingId }).IsUnique();
    }
}
