using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Models;

namespace StoreManagement.Data;

/// <summary>
/// Central Entity Framework Core database context integrating ASP.NET Core Identity and V1 inventory tables.
/// Uses minimal Fluent API only for SQL constraints, filtered indexes, enum-to-string storage, and Restrict delete behavior.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();

    public DbSet<OpeningStock> OpeningStocks => Set<OpeningStock>();
    public DbSet<OpeningStockItem> OpeningStockItems => Set<OpeningStockItem>();

    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();

    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();

    public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
    public DbSet<PurchaseReturnItem> PurchaseReturnItems => Set<PurchaseReturnItem>();

    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnItem> SalesReturnItems => Set<SalesReturnItem>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Filtered unique index (allows multiple NULL SKUs; cannot be expressed via Data Annotations alone)
        builder.Entity<Product>()
            .HasIndex(p => p.SKU)
            .IsUnique()
            .HasFilter("[SKU] IS NOT NULL");

        // Store enums as readable strings in SQL Server
        builder.Entity<OpeningStock>().Property(o => o.Status).HasConversion<string>();
        builder.Entity<Purchase>().Property(p => p.Status).HasConversion<string>();
        builder.Entity<Sale>().Property(s => s.Status).HasConversion<string>();
        builder.Entity<PurchaseReturn>().Property(r => r.Status).HasConversion<string>();
        builder.Entity<SalesReturn>().Property(r => r.Status).HasConversion<string>();
        builder.Entity<StockMovement>().Property(m => m.MovementType).HasConversion<string>();

        // SQL CHECK constraints (cannot be expressed via Data Annotations)
        builder.Entity<Product>().ToTable(t => t.HasCheckConstraint(
            "CK_Products_NonNegative",
            "[CurrentStock] >= 0 AND [MinimumStockLevel] >= 0 AND [SellingPrice] >= 0 AND [AverageCost] >= 0"));

        builder.Entity<OpeningStockItem>().ToTable(t => t.HasCheckConstraint(
            "CK_OpeningStockItems_Positive",
            "[Quantity] > 0 AND [UnitCost] >= 0 AND [LineTotal] >= 0"));

        builder.Entity<PurchaseItem>().ToTable(t => t.HasCheckConstraint(
            "CK_PurchaseItems_Positive",
            "[Quantity] > 0 AND [UnitCost] >= 0 AND [LineTotal] >= 0"));

        builder.Entity<SaleItem>().ToTable(t => t.HasCheckConstraint(
            "CK_SaleItems_Positive",
            "[Quantity] > 0 AND [UnitSellingPrice] >= 0 AND [UnitCostAtSale] >= 0 AND [LineTotal] >= 0 AND [LineCOGS] >= 0"));

        builder.Entity<PurchaseReturnItem>().ToTable(t => t.HasCheckConstraint(
            "CK_PurchaseReturnItems_Positive",
            "[Quantity] > 0 AND [UnitCost] >= 0 AND [LineTotal] >= 0"));

        builder.Entity<SalesReturnItem>().ToTable(t => t.HasCheckConstraint(
            "CK_SalesReturnItems_Positive",
            "[Quantity] > 0 AND [UnitSellingPrice] >= 0 AND [LineTotal] >= 0"));

        builder.Entity<StockMovement>().ToTable(t =>
        {
            t.HasCheckConstraint(
                "CK_StockMovements_NonNegative",
                "[QuantityIn] >= 0 AND [QuantityOut] >= 0 AND [BalanceAfter] >= 0 AND [UnitCost] >= 0");

            t.HasCheckConstraint(
                "CK_StockMovements_ExclusiveSource",
                "((CASE WHEN [OpeningStockItemId] IS NOT NULL THEN 1 ELSE 0 END) + " +
                "(CASE WHEN [PurchaseItemId] IS NOT NULL THEN 1 ELSE 0 END) + " +
                "(CASE WHEN [SaleItemId] IS NOT NULL THEN 1 ELSE 0 END) + " +
                "(CASE WHEN [PurchaseReturnItemId] IS NOT NULL THEN 1 ELSE 0 END) + " +
                "(CASE WHEN [SalesReturnItemId] IS NOT NULL THEN 1 ELSE 0 END)) = 1");
        });

        // SQLite test provider does not auto-generate SQL Server rowversion tokens
        if (!Database.IsSqlServer())
        {
            builder.Entity<Product>()
                .Property(p => p.RowVersion)
                .HasDefaultValue(Array.Empty<byte>())
                .ValueGeneratedNever();
        }

        // Prevent cascade deletes & SQL multiple-cascade-path errors on domain tables
        var modelsNamespace = typeof(Category).Namespace;
        foreach (var fk in builder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.Namespace == modelsNamespace && e.ClrType != typeof(ApplicationUser))
                     .SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
