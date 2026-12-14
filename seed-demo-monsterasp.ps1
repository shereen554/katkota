# Adds the demo data (DemoDataSeeder) to the MonsterASP database so the frontend has something to work with.
# Safe to run more than once: it only adds what is missing. Remote access must be enabled for db85541.
$ErrorActionPreference = 'Stop'
$settings = Get-Content (Join-Path $PSScriptRoot 'publish\appsettings.Production.json') -Raw | ConvertFrom-Json

$env:ConnectionStrings__DefaultConnection = $settings.ConnectionStrings.DefaultConnection.Replace(
    'Server=db85541.databaseasp.net', 'Server=db85541.public.databaseasp.net')
$env:Jwt__SigningKey = $settings.Jwt.SigningKey
# The seeder only runs in Development; this affects this local process only, not the website.
$env:ASPNETCORE_ENVIRONMENT = 'Development'

# The server is public, so do not reuse the demo password that is written in the source code.
$secure = Read-Host 'Password for the demo accounts (8+ chars, upper, lower, digit)' -AsSecureString
$env:DemoData__Password = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))

try {
    dotnet run --project (Join-Path $PSScriptRoot 'src\Ecommerce.API') -c Release --no-launch-profile -- --seed-demo
    if ($LASTEXITCODE -eq 0) { Write-Host 'Demo data added.' -ForegroundColor Green }
}
finally {
    Remove-Item Env:DemoData__Password, Env:ConnectionStrings__DefaultConnection, Env:Jwt__SigningKey -ErrorAction SilentlyContinue
}
