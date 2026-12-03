using Finnanzze.Api.Users;
using Finnanzze.Domain.Accounts;
using Finnanzze.Domain.Categories;
using Finnanzze.Domain.Common;
using Finnanzze.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Finnanzze.Api.Data;

public sealed class FinnanzzeDbContext(DbContextOptions<FinnanzzeDbContext> options, ICurrentUser currentUser)
    : DbContext(options)
{
    public const string OwnerFilter = "Owner";

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<Transfer> Transfers => Set<Transfer>();

    // Read at each query, because the context is created before the user is needed
    private Guid CurrentUserId => currentUser.Id;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinnanzzeDbContext).Assembly);

        FilterByOwner<Account>(modelBuilder);
        FilterByOwner<Category>(modelBuilder);
        FilterByOwner<Transaction>(modelBuilder);
        FilterByOwner<Transfer>(modelBuilder);
    }

    // Every decimal is money unless a column says otherwise
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

    private void FilterByOwner<TEntity>(ModelBuilder modelBuilder)
        where TEntity : Entity =>
        modelBuilder.Entity<TEntity>().HasQueryFilter(OwnerFilter, entity => entity.UserId == CurrentUserId);
}
