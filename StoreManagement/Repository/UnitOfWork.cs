using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using StoreManagement.Data;
using StoreManagement.Models;

namespace StoreManagement.Repository;

/// <summary>
/// EF Core Unit of Work wrapping <see cref="AppDbContext"/> and explicit SQL transactions.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private readonly Dictionary<Type, object> _repositories = new();
    private IDbContextTransaction? _currentTransaction;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IGenericRepository<Category> Categories => Repository<Category>();
    public IGenericRepository<Product> Products => Repository<Product>();
    public IGenericRepository<OpeningStock> OpeningStocks => Repository<OpeningStock>();
    public IGenericRepository<OpeningStockItem> OpeningStockItems => Repository<OpeningStockItem>();
    public IGenericRepository<Purchase> Purchases => Repository<Purchase>();
    public IGenericRepository<PurchaseItem> PurchaseItems => Repository<PurchaseItem>();
    public IGenericRepository<Sale> Sales => Repository<Sale>();
    public IGenericRepository<SaleItem> SaleItems => Repository<SaleItem>();
    public IGenericRepository<PurchaseReturn> PurchaseReturns => Repository<PurchaseReturn>();
    public IGenericRepository<PurchaseReturnItem> PurchaseReturnItems => Repository<PurchaseReturnItem>();
    public IGenericRepository<SalesReturn> SalesReturns => Repository<SalesReturn>();
    public IGenericRepository<SalesReturnItem> SalesReturnItems => Repository<SalesReturnItem>();
    public IGenericRepository<StockMovement> StockMovements => Repository<StockMovement>();

    public IGenericRepository<T> Repository<T>() where T : class
    {
        var type = typeof(T);
        if (!_repositories.TryGetValue(type, out var repo))
        {
            repo = new GenericRepository<T>(_context);
            _repositories[type] = repo;
        }

        return (IGenericRepository<T>)repo;
    }

    public bool IsSqlServer => _context.Database.IsSqlServer();

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction is not null)
            return;

        _currentTransaction = await _context.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction is null)
            return;

        await _currentTransaction.CommitAsync(ct);
        await _currentTransaction.DisposeAsync();
        _currentTransaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction is null)
            return;

        await _currentTransaction.RollbackAsync(ct);
        await _currentTransaction.DisposeAsync();
        _currentTransaction = null;
    }

    public Task<int> ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken ct = default)
        => _context.Database.ExecuteSqlInterpolatedAsync(sql, ct);

    public async ValueTask DisposeAsync()
    {
        if (_currentTransaction is not null)
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }

        await _context.DisposeAsync();
    }
}
