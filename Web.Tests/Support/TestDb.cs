using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Web.DAL.Context;

namespace Web.Tests.Support;

public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;

    private TestDb(SqliteConnection connection, EcommerceDbContext db)
    {
        _connection = connection;
        Db = db;
    }

    public EcommerceDbContext Db { get; }

    public static TestDb Create()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<EcommerceDbContext>().UseSqlite(connection).Options;
        var db = new EcommerceDbContext(options);
        db.Database.EnsureCreated();
        return new TestDb(connection, db);
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
