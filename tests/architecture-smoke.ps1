$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

function Assert-NoMatch($directory, $pattern, $description) {
    $matches = Get-ChildItem (Join-Path $root $directory) -Recurse -Filter '*.cs' -File |
        Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' } |
        Select-String -Pattern $pattern
    if ($matches) { throw "$description : $($matches[0].Path):$($matches[0].LineNumber)" }
}

$domainProject = Get-Content (Join-Path $root 'src/Ecommerce.Domain/Ecommerce.Domain.csproj') -Raw
$applicationProject = Get-Content (Join-Path $root 'src/Ecommerce.Application/Ecommerce.Application.csproj') -Raw
$infrastructureProject = Get-Content (Join-Path $root 'src/Ecommerce.Infrastructure/Ecommerce.Infrastructure.csproj') -Raw
if ($domainProject -match 'ProjectReference|EntityFrameworkCore|AspNetCore') { throw 'Domain must have no outward dependencies.' }
if ($applicationProject -match 'Ecommerce.Infrastructure|Ecommerce.API|EntityFrameworkCore|AspNetCore') { throw 'Application must depend inward only.' }
if ($infrastructureProject -match 'Ecommerce.API') { throw 'Infrastructure must not depend on API.' }

Assert-NoMatch 'src/Ecommerce.Domain' 'Ecommerce\.(API|Application|Infrastructure)|Microsoft\.(EntityFrameworkCore|AspNetCore)' 'Domain source crosses a layer'
Assert-NoMatch 'src/Ecommerce.Application' 'Ecommerce\.(API|Infrastructure)|Microsoft\.(EntityFrameworkCore|AspNetCore)' 'Application source crosses a layer'
Assert-NoMatch 'src/Ecommerce.API/Controllers' 'Ecommerce\.Infrastructure|EcommerceDbContext|UserManager<|RoleManager<|Microsoft\.EntityFrameworkCore|SqlException' 'A controller contains infrastructure logic'
Assert-NoMatch 'src/Ecommerce.API/Authorization' 'Ecommerce\.Infrastructure|EcommerceDbContext|UserManager<|RoleManager<' 'An authorization handler contains infrastructure logic'
Write-Output 'PASS: Clean Architecture project and source dependencies.'
