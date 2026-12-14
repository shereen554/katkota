# Uploads ./publish to ecommerce-mvp-api.runasp.net (MonsterASP.NET free site) over FTP.
# Asks for the database and FTP passwords; they are never saved in this script.
param([string]$PublishDir = (Join-Path $PSScriptRoot 'publish'))

$ErrorActionPreference = 'Stop'
$ftpHost = 'site114855.siteasp.net'
$ftpUser = 'site114855'
$siteUrl = 'https://ecommerce-mvp-api.runasp.net'

function Read-Secret([string]$prompt) {
    $s = Read-Host $prompt -AsSecureString
    [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($s))
}

# 1. Put the database password into appsettings.Production.json (first run only).
$settings = Join-Path $PublishDir 'appsettings.Production.json'
$json = [IO.File]::ReadAllText($settings)
if ($json.Contains('__DB_PASSWORD__')) {
    $dbPass = Read-Secret 'Database password (db85541 - Show it in the panel and paste here)'
    $escaped = $dbPass.Replace('\', '\\').Replace('"', '\"')
    [IO.File]::WriteAllText($settings, $json.Replace('__DB_PASSWORD__', $escaped))
    Write-Host 'Database password saved in publish\appsettings.Production.json' -ForegroundColor Green
}

# 2. Upload over FTP.
$ftpPass = Read-Secret 'FTP password (site114855 - Show it in the panel and paste here)'
$ftpPass = $ftpPass.Trim()
# curl config file with a quoted user:password, so characters like # ? are kept as-is.
$netrc = Join-Path $env:TEMP ("ftp-" + [guid]::NewGuid() + '.curlrc')
$quoted = ("${ftpUser}:$ftpPass").Replace('\', '\\').Replace('"', '\"')
[IO.File]::WriteAllText($netrc, "user = `"$quoted`"`n")
try {
    $base = "ftp://$ftpHost/wwwroot"
    $offline = Join-Path $env:TEMP 'app_offline.htm'
    [IO.File]::WriteAllText($offline, '<h1>Updating, back in a minute.</h1>')
    curl.exe -sS -K $netrc -T $offline "$base/app_offline.htm"
    if ($LASTEXITCODE -ne 0) { throw 'FTP login/upload failed. Check the FTP password.' }

    $root = (Resolve-Path $PublishDir).Path.TrimEnd('\')
    $files = Get-ChildItem $root -Recurse -File
    $i = 0
    foreach ($f in $files) {
        $i++
        $rel = $f.FullName.Substring($root.Length + 1).Replace('\', '/')
        Write-Progress -Activity 'Uploading' -Status $rel -PercentComplete ($i * 100 / $files.Count)
        curl.exe -sS -K $netrc --ftp-create-dirs -T $f.FullName "$base/$rel"
        if ($LASTEXITCODE -ne 0) { throw "Upload failed: $rel" }
    }
    curl.exe -sS -K $netrc -Q 'DELE wwwroot/app_offline.htm' "ftp://$ftpHost/" -o NUL
    Write-Host "Uploaded $($files.Count) files." -ForegroundColor Green
}
finally {
    Remove-Item $netrc -Force -ErrorAction SilentlyContinue
}

# 3. First start creates the database tables; give it a moment.
Write-Host 'Waiting for the API to start...'
foreach ($try in 1..6) {
    Start-Sleep -Seconds 10
    try {
        $r = Invoke-WebRequest "$siteUrl/swagger/index.html" -UseBasicParsing -TimeoutSec 60
        if ($r.StatusCode -eq 200) { Write-Host "Swagger is live: $siteUrl/swagger" -ForegroundColor Green; exit 0 }
    } catch { Write-Host "  not ready yet ($($_.Exception.Message))" }
}
Write-Host 'API did not answer yet. Check Logs > Error logs in the panel, or tell Claude.' -ForegroundColor Yellow
