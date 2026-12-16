using BasicCrm.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Tests.Support;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        using var dbContext = CreateDbContext();
        dbContext.Database.Migrate();
    }

    public CrmDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<CrmDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
