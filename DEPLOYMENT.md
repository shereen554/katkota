# Deploying the API to a free server (for the frontend team)

Recommended free host: **MonsterASP.NET** (free ASP.NET Core hosting with a free SQL Server database, no credit card).
Any IIS / Windows host with SQL Server works the same way.

## 1. Create the site and database (in the host panel)
1. Sign up and create a free website (you get a URL like `yourname.runasp.net`).
2. Create a free **MS SQL** database and copy its server, database name, user and password.
3. Make sure the site's .NET version supports **.NET 10** (or choose "self-contained" in step 3).

## 2. Prepare `appsettings.Production.json`
Copy `docs/deploy/appsettings.Production.example.json` to `publish/appsettings.Production.json` and fill in:
- `ConnectionStrings:DefaultConnection` — from the database panel.
- `Jwt:SigningKey` — generate one in PowerShell:
  `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`
- Keep `Database:MigrateOnStartup = true` (creates the tables on first start) and `Swagger:Enabled = true`.

Never commit this file (it is in `.gitignore`).

## 3. Publish
```powershell
dotnet publish src/Ecommerce.API/Ecommerce.API.csproj -c Release -o ./publish
```
If the host does not have the .NET 10 runtime, publish self-contained instead:
```powershell
dotnet publish src/Ecommerce.API/Ecommerce.API.csproj -c Release -r win-x64 --self-contained true -o ./publish
```

## 4. Upload
Upload the **contents** of `publish/` (including `appsettings.Production.json` and `web.config`) to the site root
with the host's FTP or Web Deploy details.

## 5. Create the first Admin
From your PC, pointing at the remote database (the host must allow remote DB connections):
```powershell
$env:ConnectionStrings__DefaultConnection="<remote connection string>"
$env:Jwt__SigningKey="<same key>"
$env:BootstrapAdmin__FullName="Admin"; $env:BootstrapAdmin__Email="admin@example.com"; $env:BootstrapAdmin__Password="<strong password>"
dotnet run --project src/Ecommerce.API -- --bootstrap-admin
```

## 6. Share with the frontend
- Swagger UI: `https://<your-site>/swagger`
- OpenAPI JSON: `https://<your-site>/openapi/v1.json`
- CORS already allows any origin, so the frontend can call it from localhost.

Notes: free plans have limited storage/bandwidth and may sleep when idle (first request is slower).
Turn `Swagger:Enabled` off before real production use.
