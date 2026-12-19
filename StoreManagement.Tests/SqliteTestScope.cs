using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Data;
using StoreManagement.Models;
using StoreManagement.Repository;

namespace StoreManagement.Tests;

internal sealed class SqliteTestScope : IAsyncDisposable
{
    public SqliteConnection Connection { get; }
    public AppDbContext DbContext { get; }
    public UnitOfWork UnitOfWork { get; }
    public string AdminUserId { get; } = "test-admin-id";

    private SqliteTestScope(SqliteConnection connection, AppDbContext dbContext)
    {
        Connection = connection;
        DbContext = dbContext;
        UnitOfWork = new UnitOfWork(dbContext);
    }

    public static async Task<SqliteTestScope> CreateAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var scope = new SqliteTestScope(connection, db);
        await scope.SeedUserAsync();
        return scope;
    }

    private async Task SeedUserAsync()
    {
        DbContext.Users.Add(new ApplicationUser
        {
            Id = AdminUserId,
            UserName = "admin",
            NormalizedUserName = "ADMIN",
            Email = "admin@store.local",
            NormalizedEmail = "ADMIN@STORE.LOCAL",
            DisplayName = "Test Admin",
            IsActive = true,
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString()
        });
        await DbContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await UnitOfWork.DisposeAsync();
        await Connection.DisposeAsync();
    }
}
