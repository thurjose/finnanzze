using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.Users;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.CreditCards;
using Finnanzze.Domain.Installments;
using Finnanzze.Domain.Notifications;
using Finnanzze.Domain.Preferences;
using Finnanzze.Domain.Rules;
using Finnanzze.Domain.Sync;
using Finnanzze.Domain.Transactions;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Data;

public sealed class FinnanzzeDbContext(DbContextOptions<FinnanzzeDbContext> options, ICurrentUser currentUser)
    : IdentityUserContext<User, Guid>(options)
{
    public const string OwnerFilter = "Owner";

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<Transfer> Transfers => Set<Transfer>();

    public DbSet<CreditCard> CreditCards => Set<CreditCard>();

    public DbSet<Bill> Bills => Set<Bill>();

    public DbSet<InstallmentPurchase> InstallmentPurchases => Set<InstallmentPurchase>();

    public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<NotificationSetting> NotificationSettings => Set<NotificationSetting>();

    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();

    public DbSet<KnownDevice> KnownDevices => Set<KnownDevice>();

    public DbSet<BankConnection> BankConnections => Set<BankConnection>();

    public DbSet<ExternalAccount> ExternalAccounts => Set<ExternalAccount>();

    public DbSet<SyncRun> SyncRuns => Set<SyncRun>();

    public DbSet<PluggySettings> PluggySettings => Set<PluggySettings>();

    public DbSet<DismissedTransfer> DismissedTransfers => Set<DismissedTransfer>();

    public DbSet<CategoryRule> CategoryRules => Set<CategoryRule>();

    public DbSet<CategoryMapping> CategoryMappings => Set<CategoryMapping>();

    // Read at each query, because the context is created before the user is needed
    private Guid CurrentUserId => currentUser.Id;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(FinnanzzeDbContext).Assembly);

        FilterByOwner<Account>(builder);
        FilterByOwner<Category>(builder);
        FilterByOwner<Transaction>(builder);
        FilterByOwner<Transfer>(builder);
        FilterByOwner<CreditCard>(builder);
        FilterByOwner<Bill>(builder);
        FilterByOwner<InstallmentPurchase>(builder);
        FilterByOwner<UserPreferences>(builder);
        FilterByOwner<Notification>(builder);
        FilterByOwner<NotificationSetting>(builder);
        FilterByOwner<PushSubscription>(builder);
        FilterByOwner<KnownDevice>(builder);
        FilterByOwner<BankConnection>(builder);
        FilterByOwner<ExternalAccount>(builder);
        FilterByOwner<SyncRun>(builder);
        FilterByOwner<PluggySettings>(builder);
        FilterByOwner<DismissedTransfer>(builder);
        FilterByOwner<CategoryRule>(builder);
        FilterByOwner<CategoryMapping>(builder);
    }

    // Every decimal is money unless a column says otherwise
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

    private void FilterByOwner<TEntity>(ModelBuilder modelBuilder)
        where TEntity : Entity =>
        modelBuilder.Entity<TEntity>().HasQueryFilter(OwnerFilter, entity => entity.UserId == CurrentUserId);
}
