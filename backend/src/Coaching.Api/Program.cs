using Coaching.Infrastructure;
using Coaching.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Local par: dotnet user-secrets. Azure par baad me: App Service setting / Key Vault. Code same rahega.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Default set nahi hai. backend/README.md me user-secrets wala step dekho.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// GET /health -> "Healthy" agar API chal rahi hai aur database se connect ho pa rahi hai
app.MapHealthChecks("/health");

app.Run();
