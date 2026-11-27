using Microsoft.Data.SqlClient;
using System.Data;
using CloudCapacity.OrderManagement.Core.DAL;
using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.DAL.EF.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace CloudCapacity.OrderManagement.DAL.EF.Context;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options,
    ILogger<ApplicationDbContext> logger)
    : DbContext(options), IOrderUnitOfWork
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<IpAddress> IpAddresses => Set<IpAddress>();
    public DbSet<LedgerAccount> LedgerAccounts => Set<LedgerAccount>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    public async Task<T> WithCustomerLockAsync<T>(string customerId, Func<Task<T>> action,
        CancellationToken cancellationToken)
    {
        var resource = "cloud-capacity:customer:" + customerId;
        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await Database.ExecuteSqlRawAsync(
                "EXEC @result = sys.sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0",
                [result, new SqlParameter("@resource", resource)], cancellationToken);
            if ((int)result.Value < 0)
                throw new DBConcurrencyException("The customer already has an order operation in progress.");

            try
            {
                return await action();
            }
            finally
            {
                await Database.ExecuteSqlInterpolatedAsync(
                    $"EXEC sys.sp_releaseapplock @Resource = {resource}, @LockOwner = 'Session'", CancellationToken.None);
            }
        }
        finally
        {
            await Database.CloseConnectionAsync();
        }
    }

    public async Task<T> ExecuteTransactionalAsync<T>(Func<Task<T>> action,
        CancellationToken cancellationToken)
    {
        await using var transaction = await Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,
            cancellationToken);

        try
        {
            var result = await action();
            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            try
            {
                if (transaction.GetDbTransaction().Connection is not null)
                    await transaction.RollbackAsync(cancellationToken);
            }
            catch (Exception rollbackException)
            {
                logger.LogError(rollbackException, "Failed to roll back the order transaction.");
            }

            ChangeTracker.Clear();
            throw;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Latin1_General_100_BIN2");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        DemoInventory.Configure(modelBuilder);
    }
}
