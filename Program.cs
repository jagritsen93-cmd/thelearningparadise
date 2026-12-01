using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using TheLearningParadise.Data;
using TheLearningParadise.Services;

var builder = WebApplication.CreateBuilder(args);

// Keep the development SQL Server target deterministic. This also prevents a
// stale environment/user-secret connection string without Initial Catalog from
// breaking database recovery with EnsureDeleted.
const string defaultSqlServerConnection =
    "Server=.\\SQLEXPRESS;Database=TheLearningParadise;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";
var configuredConnection = builder.Configuration.GetConnectionString("DefaultConnection");
var connectionString = string.IsNullOrWhiteSpace(configuredConnection)
    ? defaultSqlServerConnection
    : configuredConnection;

// If an overridden connection string does not specify a database, force the
// expected development database rather than allowing EnsureDeleted/SQL Server
// to fail with 'Initial Catalog' missing.
var csBuilder = new SqlConnectionStringBuilder(connectionString);
if (string.IsNullOrWhiteSpace(csBuilder.InitialCatalog))
    csBuilder.InitialCatalog = "TheLearningParadise";
connectionString = csBuilder.ConnectionString;

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<ILinkPreviewService, LinkPreviewService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // This project uses the current EF model as the development schema source.
    // We deliberately avoid mixing EnsureCreated with MigrateAsync: a database
    // created by EnsureCreated has no migration history, so calling MigrateAsync
    // on the next launch can try to create the same tables again.
    var healthy = false;
    try
    {
        healthy = await ApplicationSchemaExistsAsync(db);
    }
    catch
    {
        healthy = false;
    }

    if (!healthy)
    {
        // The old database may contain only __EFMigrationsHistory, so
        // EnsureCreated cannot repair it while the database itself exists.
        // Drop it explicitly through the master database, then create the
        // current schema from the EF model. This is development-only recovery.
        await ResetDevelopmentDatabaseAsync(connectionString);
        await db.Database.EnsureCreatedAsync();
    }

    // Add any tables/columns introduced after the database was first created (keeps all existing data).
    await DatabaseUpgrade.ApplyAsync(db);

    await SeedData.InitializeAsync(
        db,
        scope.ServiceProvider.GetRequiredService<IPasswordService>());

    // Make sure every course has a full question bank and the payment settings row exists.
    await AssessmentSeeder.EnsureAsync(db);
    if (!await db.PaymentSettings.AnyAsync())
    {
        var settings = new TheLearningParadise.Models.PaymentSettings
        {
            Instructions = "Scan the Fonepay QR with your mobile banking or wallet app, pay the exact amount shown, write the order ID in the remark, then upload your payment screenshot."
        };
        // The Fonepay QR that ships with the project becomes the starting bank QR (replace it under Admin > Payment settings).
        var webRoot = string.IsNullOrWhiteSpace(app.Environment.WebRootPath)
            ? Path.Combine(app.Environment.ContentRootPath, "wwwroot")
            : app.Environment.WebRootPath;
        if (File.Exists(Path.Combine(webRoot, "uploads", "qr", "fonepay-qr.jpeg")))
        {
            settings.QrImageUrl = "/uploads/qr/fonepay-qr.jpeg";
            settings.BankName = "Fonepay";
        }
        db.PaymentSettings.Add(settings);
        await db.SaveChangesAsync();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();

static async Task<bool> ApplicationSchemaExistsAsync(AppDbContext db)
{
    await db.Database.OpenConnectionAsync();
    try
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.Notifications', N'U') IS NULL OR COL_LENGTH(N'dbo.Resources', N'PdfUrl') IS NULL OR COL_LENGTH(N'dbo.Progress', N'Module1Completed') IS NULL OR COL_LENGTH(N'dbo.Progress', N'Module5Completed') IS NULL THEN 0 ELSE 1 END";
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) == 1;
    }
    finally
    {
        await db.Database.CloseConnectionAsync();
    }
}



static async Task ResetDevelopmentDatabaseAsync(string connectionString)
{
    var cs = new SqlConnectionStringBuilder(connectionString)
    {
        InitialCatalog = "master"
    };

    await using var connection = new SqlConnection(cs.ConnectionString);
    await connection.OpenAsync();

    await using var command = connection.CreateCommand();
    command.CommandText = @"
IF DB_ID(N'TheLearningParadise') IS NOT NULL
BEGIN
    ALTER DATABASE [TheLearningParadise] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [TheLearningParadise];
END";
    await command.ExecuteNonQueryAsync();
}
