
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using SportSphere.Data;
using SportSphere.Hubs;
using SportSphere.Models;
using SportSphere.Services;
using Microsoft.EntityFrameworkCore.Storage;

var builder = WebApplication.CreateBuilder(args);

//Email services addding 
builder.Services
    .AddOptions<EmailSettings>()
    .Bind(builder.Configuration.GetSection("EmailSettings"))
    .Validate(
        settings => !string.IsNullOrWhiteSpace(settings.SmtpServer),
        "SMTP server is required.")
    .Validate(
        settings => settings.Port > 0 && settings.Port <= 65535,
        "A valid SMTP port is required.")
    .Validate(
        settings => !string.IsNullOrWhiteSpace(settings.SenderEmail),
        "Sender email is required.")
    .Validate(
        settings => !string.IsNullOrWhiteSpace(settings.Username),
        "SMTP username is required.")
    .Validate(
        settings => !string.IsNullOrWhiteSpace(settings.Password),
        "SMTP password is required.")
    .ValidateOnStart();

// Register DbContext
builder.Services.AddDbContext<SportSphereContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SportSphereConnection"),
        sqlOptions => sqlOptions.MigrationsHistoryTable("__SportSphereMigrationsHistory")
    )
);

// Register application services
builder.Services.AddScoped<ClubManagerAccessService>();

//Register the Notfication service
builder.Services.AddScoped<TournamentNotificationService>();
builder.Services.AddTransient<
    SportSphere.Services.IEmailSender,
    SportSphere.Services.SmtpEmailSender>();
builder.Services.AddSignalR();

//FotballEventValidationService registration
builder.Services.AddScoped<IFootballEventValidationService, FootballEventValidationService>();
// We have kept the service scoped becuase , it will use SporSphereContext which is scoped

builder.Services.AddScoped<
    IFootballScoringService,
    FootballScoringService>();


builder.Services.AddScoped<TournamentLifecycleService>();
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<TournamentCompletionBackgroundService>();
}// Register MVC services
builder.Services.AddControllersWithViews();

// Register ASP.NET Core Identity
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    // Password settings
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    // User settings
    options.User.RequireUniqueEmail = true;

    // Lockout settings
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

})
.AddEntityFrameworkStores<SportSphereContext>()
.AddDefaultTokenProviders();

// Read Microsoft authentication configuration
var microsoftClientId =
    builder.Configuration["Authentication:Microsoft:ClientId"];

var microsoftClientSecret =
    builder.Configuration["Authentication:Microsoft:ClientSecret"];

if (!builder.Environment.IsEnvironment("Testing") && (string.IsNullOrWhiteSpace(microsoftClientId) ||
    string.IsNullOrWhiteSpace(microsoftClientSecret)))
{
    throw new InvalidOperationException(
        "Microsoft authentication credentials are missing.");
}

// Register Microsoft authentication
builder.Services.AddAuthentication()
    .AddMicrosoftIdentityWebApp(
        builder.Configuration.GetSection("Authentication:Microsoft"),
        openIdConnectScheme: "Microsoft",
        cookieScheme: null
    );

// Configure OpenID Connect
builder.Services.Configure<OpenIdConnectOptions>(
    "Microsoft",
    options =>
    {
        options.ResponseType = "code";
        options.UsePkce = true;
    }
);

var app = builder.Build();
if (app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();

    var context = scope.ServiceProvider
        .GetRequiredService<SportSphereContext>();

    await context.Database.EnsureCreatedAsync();
}

app.MapHub<TournamentNotificationHub>(
    "/hubs/tournament-notifications");

app.MapHub<MatchScoringHub>(
    "/hubs/match-scoring");

// Seed application roles
using (var scope = app.Services.CreateScope())
{
    var roleManager =
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles =
    {
        "Admin",
        "ClubManager",
        "NormalUser",
        "MatchOfficial"
    };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result =
                await roleManager.CreateAsync(new IdentityRole(role));

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create role {role}: " +
                    string.Join(", ",
                        result.Errors.Select(e => e.Description))
                );
            }
        }
    }
}

// Development-only command to prepare the initial Admin provisioning test
//if (args.Length == 2 &&
//    args[0].Equals("--remove-admin-role",
//        StringComparison.OrdinalIgnoreCase))
//{
//    if (!app.Environment.IsDevelopment())
//    {
//        Console.WriteLine(
//            "This operation is allowed only in Development.");
//        return;
//    }

//    using var scope = app.Services.CreateScope();

//    var userManager =
//        scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

//    var email = args[1].Trim();

//    var user = await userManager.FindByEmailAsync(email);

//    if (user == null)
//    {
//        Console.WriteLine("User not found.");
//        return;
//    }

//    if (!await userManager.IsInRoleAsync(user, "Admin"))
//    {
//        Console.WriteLine("This user does not have the Admin role.");
//        return;
//    }

//    var result = await userManager.RemoveFromRoleAsync(user, "Admin");

//    if (result.Succeeded)
//    {
//        Console.WriteLine(
//            $"Admin role removed from {user.Email}.");
//    }
//    else
//    {
//        Console.WriteLine(
//            "Role removal failed: " +
//            string.Join(", ", result.Errors.Select(e => e.Description)));
//    }

//    return;
//}


// One-time initial Admin provisioning

// Initial Admin provisioning with concurrency protection
if (args.Length == 2 &&
    args[0].Equals("--provision-first-admin",
        StringComparison.OrdinalIgnoreCase))
{
    var email = args[1].Trim();

    if (string.IsNullOrWhiteSpace(email))
    {
        Console.WriteLine("Please provide a valid email address.");
        return;
    }

    using var scope = app.Services.CreateScope();

    var userManager =
        scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    var context =
        scope.ServiceProvider.GetRequiredService<SportSphereContext>();

    // Begin a database transaction.
    await using var transaction =
        await context.Database.BeginTransactionAsync();

    try
    {
        // Acquire an exclusive SQL Server application lock.
        // Other provisioning commands must wait for this transaction.
        await using var command =
            context.Database.GetDbConnection().CreateCommand();

        command.Transaction =
            context.Database.CurrentTransaction!.GetDbTransaction();

        command.CommandText = """
            DECLARE @result int;

            EXEC @result = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            SELECT @result;
            """;

        var resourceParameter = command.CreateParameter();
        resourceParameter.ParameterName = "@resource";
        resourceParameter.Value =
            "SportSphere_FirstAdminProvisioning";

        command.Parameters.Add(resourceParameter);

        var lockResult =
            Convert.ToInt32(await command.ExecuteScalarAsync());

        // SQL Server returns 0 or 1 when the lock is acquired.
        // Negative values indicate failure.
        if (lockResult < 0)
        {
            await transaction.RollbackAsync();

            Console.WriteLine(
                "Admin provisioning stopped: could not acquire the database lock.");

            return;
        }

        // Check whether an Admin already exists.
        var existingAdmins =
            await userManager.GetUsersInRoleAsync("Admin");

        if (existingAdmins.Count > 0)
        {
            await transaction.RollbackAsync();

            Console.WriteLine(
                "Admin provisioning stopped: an Admin already exists.");

            return;
        }

        // Find the existing account.
        var user =
            await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            await transaction.RollbackAsync();

            Console.WriteLine(
                "User not found. Register the account before provisioning Admin.");

            return;
        }

        // Assign the Admin role.
        var result =
            await userManager.AddToRoleAsync(user, "Admin");

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();

            Console.WriteLine(
                "Admin provisioning failed: " +
                string.Join(", ",
                    result.Errors.Select(e => e.Description)));

            return;
        }

        // Commit the role assignment.
        await transaction.CommitAsync();

        Console.WriteLine(
            $"Initial Admin successfully provisioned for {user.Email}.");
    }
    catch (Exception ex)
    {
        await transaction.RollbackAsync();

        Console.WriteLine(
            "An error occurred during Admin provisioning: " +
            ex.Message);
    }

    return;
}



// Configure HTTP request pipeline
if (app.Environment.IsEnvironment("Testing"))
{
    app.UseDeveloperExceptionPage();
}
else if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseStatusCodePagesWithReExecute(
    "/Home/StatusCode",
    "?code={0}"
);

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
).WithStaticAssets();

app.Run();

public partial class Program { }
