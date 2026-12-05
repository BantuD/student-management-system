# Backend (.NET 10 + PostgreSQL)

## Projects

| Project | Kaam |
|---|---|
| `Coaching.Api` | HTTP API: controllers, middleware, `Program.cs` |
| `Coaching.Domain` | Entities aur rules. Kisi framework par depend nahi karta |
| `Coaching.Infrastructure` | EF Core, PostgreSQL, tenancy, baad me file storage aur email |
| `tests/Coaching.UnitTests` | Database ke bina chalne wale tests |

Reference ki disha: `Api → Infrastructure → Domain`

## Local setup (pehli baar)

1. Tools restore karo (`dotnet-ef`, `dotnet-tools.json` me pinned hai):

   ```powershell
   dotnet tool restore
   ```

2. Database banao: `Database\CreateNewDB.bat` par double-click karo (postgres superuser ka password poochega).
   Ye `coaching_dev` database aur `coaching_app` user banata hai.

3. Connection string pehle se `src/Coaching.Api/appsettings.Development.json` me hai (`coaching_app` user, sirf local ke liye).
   Script me password badlo to wahan bhi badlo.

4. Chalao. Development me pending migrations aur demo data (2 coachings) khud lag jaate hain:

   ```powershell
   dotnet run --project src/Coaching.Api --launch-profile http
   ```

## Test karo

Browser (Chrome/Edge `*.localhost` ko khud apne computer par bhejte hain):

| URL | Expected |
|---|---|
| http://localhost:5062/health | `Healthy` |
| http://abc.localhost:5062/api/tenant/config | 200: ABC Classes ki branding |
| http://xyz.localhost:5062/api/tenant/config | 403: suspended coaching |
| http://nahi-hai.localhost:5062/api/tenant/config | 404: aisi coaching nahi |
| http://localhost:5062/api/tenant/config | 400: subdomain ke bina koi coaching nahi |

Terminal se: `curl.exe -H "Host: abc.localhost" http://localhost:5062/api/tenant/config`
VS Code / Visual Studio me: `src/Coaching.Api/Coaching.Api.http` file ke requests.

Unit tests: `dotnet test`

## Naya migration

```powershell
dotnet ef migrations add <Naam> --project src/Coaching.Infrastructure --startup-project src/Coaching.Api --output-dir Persistence/Migrations
```

> Note: app `coaching_app` (non-superuser) se connect karti hai, kyunki superuser par Row Level Security lagu nahi hoti.
> Ye password sirf local development ka hai. Production ki connection string kabhi appsettings me commit mat karna.
