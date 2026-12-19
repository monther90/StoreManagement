using StoreManagement.Models;

namespace StoreManagement.Repository;

/// <summary>
/// Coordinates repository persistence and atomic database transactions across entities.
/// </summary>
public interface IUnitOfWork : IAsyncDisposable
{
    IGenericRepository<Category> Categories { get; }
    IGenericRepository<Product> Products { get; }
    IGenericRepository<OpeningStock> OpeningStocks { get; }
    IGenericRepository<OpeningStockItem> OpeningStockItems { get; }
    IGenericRepository<Purchase> Purchases { get; }
    IGenericRepository<PurchaseItem> PurchaseItems { get; }
    IGenericRepository<Sale> Sales { get; }
    IGenericRepository<SaleItem> SaleItems { get; }
    IGenericRepository<PurchaseReturn> PurchaseReturns { get; }
    IGenericRepository<PurchaseReturnItem> PurchaseReturnItems { get; }
    IGenericRepository<SalesReturn> SalesReturns { get; }
    IGenericRepository<SalesReturnItem> SalesReturnItems { get; }
    IGenericRepository<StockMovement> StockMovements { get; }

    IGenericRepository<T> Repository<T>() where T : class;

    bool IsSqlServer { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitTransactionAsync(CancellationToken ct = default);
    Task RollbackTransactionAsync(CancellationToken ct = default);
    Task<int> ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken ct = default);
}
