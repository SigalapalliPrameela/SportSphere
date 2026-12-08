
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SportSphere.Data;

namespace SportSphere.Tests.Integration;

public class SportSphereWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:");

    public SportSphereWebApplicationFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("DetailedErrors", "true");

        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["EmailSettings:SmtpServer"] = "localhost",
                ["EmailSettings:Port"] = "1025",
                ["EmailSettings:SenderEmail"] = "test@example.com",
                ["EmailSettings:Username"] = "test",
                ["EmailSettings:Password"] = "test-password",

                ["Authentication:Microsoft:ClientId"] = "test-client-id",
                ["Authentication:Microsoft:ClientSecret"] = "test-client-secret",
                ["Authentication:Microsoft:TenantId"] = "common",
                ["Authentication:Microsoft:Instance"] =
                    "https://login.microsoftonline.com/"
            };

            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureTestServices(services =>
        {
            // Remove the original SQL Server DbContext configuration.
            services.RemoveAll<SportSphereContext>();
            services.RemoveAll<DbContextOptions<SportSphereContext>>();
            services.RemoveAll<
                IDbContextOptionsConfiguration<SportSphereContext>>();

            // Register the isolated SQLite database.
            services.AddDbContext<SportSphereContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            // Use our test authentication instead of real Microsoft login.
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    TestAuthHandler.SchemeName;

                options.DefaultChallengeScheme =
                    TestAuthHandler.SchemeName;

                options.DefaultForbidScheme =
                    TestAuthHandler.SchemeName;

                options.DefaultScheme =
                    TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName,
                options => { });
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
