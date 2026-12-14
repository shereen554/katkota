# Creates the first Admin on the MonsterASP database (remote access must be enabled for db85541).
# Reads the connection string and JWT key from publish\appsettings.Production.json; asks for the Admin details.
$ErrorActionPreference = 'Stop'
$settingsPath = Join-Path $PSScriptRoot 'publish\appsettings.Production.json'
$settings = Get-Content $settingsPath -Raw | ConvertFrom-Json

# The website uses the internal host; from this PC we use the public one.
$env:ConnectionStrings__DefaultConnection = $settings.ConnectionStrings.DefaultConnection.Replace(
    'Server=db85541.databaseasp.net', 'Server=db85541.public.databaseasp.net')
$env:Jwt__SigningKey = $settings.Jwt.SigningKey
$env:ASPNETCORE_ENVIRONMENT = 'Production'

$env:BootstrapAdmin__FullName = Read-Host 'Admin full name'
$env:BootstrapAdmin__Email = Read-Host 'Admin e-mail'
$secure = Read-Host 'Admin password (8+ chars, upper, lower, digit)' -AsSecureString
$env:BootstrapAdmin__Password = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))

try {
    dotnet run --project (Join-Path $PSScriptRoot 'src\Ecommerce.API') -c Release --no-launch-profile -- --bootstrap-admin
    if ($LASTEXITCODE -eq 0) { Write-Host 'Admin created. Sign in from Swagger with POST /api/auth/login.' -ForegroundColor Green }
}
finally {
    Remove-Item Env:BootstrapAdmin__Password, Env:ConnectionStrings__DefaultConnection, Env:Jwt__SigningKey -ErrorAction SilentlyContinue
}
