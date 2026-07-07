using CasesApi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Receipt.Tests;

public sealed class CasesApiFactory : WebApplicationFactory<Program>
{
    private SqliteConnection _connection = default!;

    public CasesApiFactory()
    {
        Initialize();
    }

    private void Initialize()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = _connection;

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CasesDbContext>>();
            services.AddDbContext<CasesDbContext>(options => options.UseSqlite(connection));
        });
    }

    public void EnsureCreated()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CasesDbContext>();
        db.Database.EnsureCreated();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection?.Dispose();
        }
        base.Dispose(disposing);
    }
}
