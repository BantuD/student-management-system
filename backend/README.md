# Backend (.NET 10 + PostgreSQL)

## Projects

| Project | Kaam |
|---|---|
| `Coaching.Api` | HTTP API: controllers, middleware, `Program.cs` |
| `Coaching.Domain` | Entities aur rules. Kisi framework par depend nahi karta |
| `Coaching.Infrastructure` | EF Core, PostgreSQL, baad me file storage aur email |

Reference ki disha: `Api → Infrastructure → Domain`

## Local setup (pehli baar)

1. Database banao (postgres user ka password poochega):

   ```powershell
   & "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -c "CREATE DATABASE coaching_dev;"
   ```

2. Connection string user-secrets me rakho. Ye repo ke bahar store hota hai, isliye password git me nahi jayega:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=coaching_dev;Username=postgres;Password=<APNA_PASSWORD>" --project src/Coaching.Api
   ```

3. Chalao aur check karo:

   ```powershell
   dotnet run --project src/Coaching.Api --launch-profile http
   # doosre terminal me:
   curl http://localhost:5062/health   # -> Healthy
   ```

> Note: abhi `postgres` (superuser) se connect kar rahe hain. Step 3 me app ke liye alag non-superuser role banega, kyunki superuser par Row Level Security lagu nahi hoti.
