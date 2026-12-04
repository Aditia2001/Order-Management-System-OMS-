using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OMS.API.Data;

namespace OMS.Tests.Fixtures;

public class OmsWebApplicationFactory
    : WebApplicationFactory<Program>
{
  private const string ConnectionString =
      "Server=localhost;" +
      "Database=OMS_TEST_DB;" +
      "Trusted_Connection=True;" +
      "TrustServerCertificate=True;";

  public OmsWebApplicationFactory()
  {
    Environment.SetEnvironmentVariable(
        "Jwt__Key",
        "OMS-Test-Only-Secret-Key-12345678901234567890"
    );
  }


    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        ConnectionString,

                    ["Jwt:Key"] =
                        "OMS-Test-Only-Secret-Key-12345678901234567890",

                    ["Jwt:Issuer"] = "OMS.API",

                    ["Jwt:Audience"] = "OMS.Web",

                    ["Jwt:ExpiryMinutes"] = "120",

                    ["Seed:AdminPassword"] = "Admin"
                }
            );
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(ConnectionString));
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        // Safety check
        if (context.Database.GetDbConnection().Database
            != "OMS_TEST_DB")
        {
            throw new InvalidOperationException(
                "Testing must use OMS_TEST_DB.");
        }

        await context.Database.EnsureDeletedAsync();

        await context.Database.MigrateAsync();

        await DbSeeder.SeedAsync(context, configuration);
    }
}