using DevBoard.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DevBoard.Api.Tests;

public sealed class DevBoardApiFactory : WebApplicationFactory<Program>
{
    private const string TestJwtKey = "test-only-signing-key-0123456789-abcdefghij";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    static DevBoardApiFactory()
    {
        // Program reads the JWT settings while the host is being built, before
        // ConfigureAppConfiguration callbacks from WebApplicationFactory apply.
        Environment.SetEnvironmentVariable("Jwt__Key", TestJwtKey);
        Environment.SetEnvironmentVariable("Jwt__Issuer", "devboard-tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "devboard-tests");
        Environment.SetEnvironmentVariable("Database__Provider", "Sqlite");
        Environment.SetEnvironmentVariable("Database__SeedDemoData", "false");
    }

    public DevBoardApiFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Sqlite",
                ["Database:SeedDemoData"] = "false",
                ["Jwt:Key"] = "test-only-signing-key-0123456789-abcdefghij",
                ["Jwt:Issuer"] = "devboard-tests",
                ["Jwt:Audience"] = "devboard-tests",
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
