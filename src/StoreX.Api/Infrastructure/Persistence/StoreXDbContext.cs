using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

using StoreX.Api.Infrastructure.Persistence.Auditing;
using StoreX.Api.Modules.Accounting.Domain;
using StoreX.Api.Modules.Organization.Entities;
using StoreX.Api.Modules.Parties.Domain;
using StoreX.Api.Modules.Treasury.Domain;
using StoreX.Api.Shared;

namespace StoreX.Api.Infrastructure.Persistence;

public sealed class StoreXDbContext : DbContext
{
    public StoreXDbContext(
        DbContextOptions<StoreXDbContext> options)
        : base(options)
    {
    }

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<AccountingPeriod> AccountingPeriods => Set<AccountingPeriod>();

    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();

    public DbSet<JournalLine> JournalLines => Set<JournalLine>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<Cashbox> Cashboxes => Set<Cashbox>();

    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();

    public DbSet<Receipt> Receipts => Set<Receipt>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<CashTransfer> CashTransfers => Set<CashTransfer>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(StoreXDbContext).Assembly);

        // Apply a global soft-delete filter to all applicable entities.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                continue;

            if (entityType.BaseType is not null)
                continue;

            var parameter = Expression.Parameter(
                entityType.ClrType,
                "entity");

            var isDeletedProperty = Expression.Call(
                typeof(EF),
                nameof(EF.Property),
                new[] { typeof(bool) },
                parameter,
                Expression.Constant(nameof(ISoftDeletable.IsDeleted)));

            var filter = Expression.Lambda(
                Expression.Not(isDeletedProperty),
                parameter);

            modelBuilder.Entity(entityType.ClrType)
                .HasQueryFilter(filter);
        }
    }
}
