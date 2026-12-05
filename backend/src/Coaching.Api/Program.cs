using Coaching.Api.Auth;
using Coaching.Api.Middleware;
using Coaching.Domain.Users;
using Coaching.Infrastructure;
using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Local: appsettings.Development.json (Database\CreateNewDB.bat wala coaching_app user).
// Azure par baad me: App Service setting / Key Vault. Code same rahega.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Default set nahi hai. backend/README.md ka setup dekho.");

builder.Services.AddInfrastructure(connectionString,
    tenancy => builder.Configuration.GetSection(TenancyOptions.SectionName).Bind(tenancy));

// ---- Auth: JWT -------------------------------------------------------------
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
jwt.Validate(); // key na ho ya chhoti ho to app start hi na ho
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<JwtTokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // claims ke naam waise hi rahein: sub, role, tenant_id
        options.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = JwtTokenService.CreateKey(jwt.SigningKey),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = AppClaims.Name,
            RoleClaimType = AppClaims.Role // [Authorize(Roles = "Owner")] isi claim ko dekhta hai
        };
    });
builder.Services.AddAuthorization();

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
    scope.ServiceProvider.GetRequiredService<TenantContext>().UseSystemContext(); // seeding kisi ek coaching ka kaam nahi
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DevDataSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());

    app.MapOpenApi();
}

app.UseHttpsRedirection();

// UseHealthChecks (middleware) yahin chal kar response de deta hai, tenant middleware tak pahunchta hi nahi.
// (MapHealthChecks endpoint hota, jo saare middleware ke BAAD chalta - tab unknown subdomain par 404 aata.)
app.UseHealthChecks("/health");

// Order zaroori hai:
app.UseMiddleware<TenantResolutionMiddleware>(); // 1. subdomain -> kaunsi coaching
app.UseAuthentication();                         // 2. token -> kaun user
app.UseMiddleware<TenantTokenGuardMiddleware>(); // 3. user isi coaching ka hai?
app.UseAuthorization();                          // 4. role allowed hai?
app.MapControllers();

app.Run();
