# Backend (.NET 10 + PostgreSQL)

## Projects

| Project | Kaam |
|---|---|
| `Coaching.Api` | HTTP API: controllers, middleware, JWT, `Program.cs` |
| `Coaching.Domain` | Entities aur rules. Kisi framework par depend nahi karta |
| `Coaching.Infrastructure` | EF Core, PostgreSQL, tenancy, RLS |
| `tests/Coaching.UnitTests` | Database ke bina chalne wale tests |
| `tests/Coaching.IntegrationTests` | Asli local Postgres par: tenant isolation aur RLS ka saboot |

Reference ki disha: `Api → Infrastructure → Domain`

## Local setup (pehli baar)

1. Tools restore karo (`dotnet-ef`, `dotnet-tools.json` me pinned hai):

   ```powershell
   dotnet tool restore
   ```

2. Database banao: `Database\CreateNewDB.bat` par double-click karo (postgres superuser ka password poochega).
   Ye `coaching_dev` database aur `coaching_app` user banata hai.

3. Connection string aur JWT dev key pehle se `src/Coaching.Api/appsettings.Development.json` me hain (sirf local ke liye).

4. Chalao. Development me pending migrations aur demo data khud lag jaate hain:

   ```powershell
   dotnet run --project src/Coaching.Api --launch-profile http
   ```

## Demo logins (sirf Development)

| Coaching | URL | Phone | Password | Role |
|---|---|---|---|---|
| ABC Classes | abc.localhost | 9000000001 | Owner@123 | Owner |
| ABC Classes | abc.localhost | 9000000002 | Teacher@123 | Teacher |
| ABC Classes | abc.localhost | 9000000003 | Student@123 | Student |
| PQR Institute | pqr.localhost | 9000000001 | Owner@123 | Owner (wahi phone, alag coaching) |
| XYZ Academy | xyz.localhost | - | - | Suspended |

## API

| Endpoint | Kaun | Kaam |
|---|---|---|
| `GET /health` | koi bhi | API + DB check |
| `GET /api/tenant/config` | koi bhi (coaching subdomain par) | Logo, naam, theme |
| `POST /api/auth/login` | koi bhi (coaching subdomain par) | `{ phone, password }` → JWT |
| `GET /api/auth/me` | logged in | Current user |
| `GET /api/users` | Owner, Staff | Is coaching ke users |

Sabse aasaan testing: VS Code / Visual Studio me `src/Coaching.Api/Coaching.Api.http`.

## Tenant isolation: 3 layers

| Layer | Kahan | Kya karta hai |
|---|---|---|
| Query filter | `AppDbContext.ApplyTenantQueryFilters` | Har query me `tenant_id = current` khud lagta hai |
| SaveChanges guard | `AppDbContext.ApplyTenantRules` | Nayi row me tenant khud set; doosri coaching ki row likhna blocked |
| Postgres RLS | `RlsMigrationExtensions` + `TenantSessionInterceptor` | Code me bug ho tab bhi DB doosri coaching ki rows nahi deta |

Na tenant, na System mode → database kuch nahi dikhata (fail closed).
System mode (`TenantContext.UseSystemContext()`) sirf seeding/jobs/platform admin ke liye.

### Nayi tenant table banate waqt (checklist)

1. Entity par `ITenantEntity` lagao (query filter aur SaveChanges guard khud lag jayenge)
2. Index `tenant_id` se shuru karo, jaise `(tenant_id, batch_id, date)`
3. Migration ke `Up` me `migrationBuilder.EnableTenantRls("table_name");`, `Down` me `DisableTenantRls`
4. `dotnet test`: `Every_tenant_table_has_forced_rls_and_policy` step 3 bhoolne par fail hoga

## Tests

```powershell
dotnet test                               # sab
dotnet test tests/Coaching.UnitTests      # bina database
```

Integration tests local `coaching_dev` par chalte hain. Har test transaction me hota hai aur rollback hota hai, isliye data nahi badalta.
Doosra database: `COACHING_TEST_DB` env variable.

## Naya migration

```powershell
dotnet ef migrations add <Naam> --project src/Coaching.Infrastructure --startup-project src/Coaching.Api --output-dir Persistence/Migrations
```

> App `coaching_app` (non-superuser) se connect karti hai, kyunki superuser par Row Level Security lagu nahi hoti.
> `appsettings.Development.json` ke password aur JWT key sirf local ke liye hain. Production ki values kabhi commit mat karna (Azure Key Vault / App Service settings).
