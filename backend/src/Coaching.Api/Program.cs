using Coaching.Api.Middleware;
using Coaching.Infrastructure;
using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Local: appsettings.Development.json (Database\CreateNewDB.bat wala coaching_app user).
// Azure par baad me: App Service setting / Key Vault. Code same rahega.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Default set nahi hai. backend/README.md ka setup dekho.");

builder.Services.AddInfrastructure(connectionString,
    tenancy => builder.Configuration.GetSection(TenancyOptions.SectionName).Bind(tenancy));
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Sirf local: pending migrations apply + demo data. Production me migrations deploy ke waqt alag chalenge.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DevDataSeeder.SeedAsync(db);

    app.MapOpenApi();
}

app.UseHttpsRedirection();

// GET /health -> "Healthy" agar API chal rahi hai aur database se connect ho pa rahi hai.
// UseHealthChecks (middleware) yahin chal kar response de deta hai, tenant middleware tak pahunchta hi nahi.
// (MapHealthChecks endpoint hota, jo saare middleware ke BAAD chalta - tab unknown subdomain par 404 aata.)
app.UseHealthChecks("/health");

app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();
