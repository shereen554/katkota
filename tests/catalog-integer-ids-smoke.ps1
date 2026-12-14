param([string]$BaseUrl = 'http://localhost:5188')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = [System.Net.Http.HttpClient]::new()
$settings = Get-Content (Join-Path $PSScriptRoot '../src/Ecommerce.API/appsettings.json') -Raw | ConvertFrom-Json
$db = [System.Data.SqlClient.SqlConnection]::new($settings.ConnectionStrings.DefaultConnection)
$db.Open()
$suffix = [guid]::NewGuid().ToString('N')
$email = "catalog-int-$suffix@example.invalid"
$password = "TestAa1!$suffix"
$ids = @{}
$userId = $null

function Request($method, $path, $body, $token, $expected) {
    $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), "$BaseUrl$path")
    $request.Headers.Add('Accept-Language', 'en')
    if ($token) { $request.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $token) }
    if ($null -ne $body) { $request.Content = [System.Net.Http.StringContent]::new(($body | ConvertTo-Json), [Text.Encoding]::UTF8, 'application/json') }
    $response = $client.SendAsync($request).GetAwaiter().GetResult()
    $content = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    if ([int]$response.StatusCode -ne $expected) { throw "$method $path expected $expected, got $([int]$response.StatusCode): $content" }
    if ($content) { return $content | ConvertFrom-Json }
}

function Execute($sql, $id, $type) {
    $command = $db.CreateCommand()
    $command.CommandText = $sql
    $command.Parameters.Add('@id', $type).Value = $id
    $command.ExecuteNonQuery() | Out-Null
    $command.Dispose()
}

try {
    $registered = Request POST /api/auth/register @{fullName='Catalog integer test'; email=$email; password=$password; confirmPassword=$password} $null 201
    $userId = [guid]$registered.id
    Execute "INSERT INTO AspNetUserRoles(UserId,RoleId) SELECT @id,Id FROM AspNetRoles WHERE NormalizedName='ADMIN'" $userId ([System.Data.SqlDbType]::UniqueIdentifier)
    $admin = (Request POST /api/auth/login @{email=$email;password=$password} $null 200).accessToken

    $company = Request POST /api/companies @{name="Company-$suffix"} $admin 201
    $ids.company = [int]$company.id
    $brand = Request POST /api/brands @{name="Brand-$suffix";companyId=$ids.company} $admin 201
    $ids.brand = [int]$brand.id
    $company2 = Request POST /api/companies @{name="Company-2-$suffix"} $admin 201
    $ids.company2 = [int]$company2.id
    Request POST /api/brands @{name=" brand-$suffix ";companyId=$ids.company2} $admin 409 | Out-Null
    $linked = Request PUT "/api/brands/$($ids.brand)/companies/$($ids.company2)" $null $admin 200
    if ($ids.company2 -notin $linked.companyIds) { throw 'Second company link was not saved.' }
    Request PUT "/api/brands/$($ids.brand)/companies/$($ids.company2)" $null $admin 200 | Out-Null
    $companyBrands = Request GET "/api/brands?companyId=$($ids.company2)" $null $admin 200
    if (@($companyBrands | Where-Object { $_.id -eq $ids.brand }).Count -ne 1) { throw 'Shared Brand was not listed exactly once.' }
    $category = Request POST /api/categories @{name='Category';slug="category-$suffix"} $admin 201
    $ids.category = [int]$category.id
    $product = Request POST /api/products @{name='Product';slug="product-$suffix";brandId=$ids.brand;categoryId=$ids.category} $admin 201
    $ids.product = [int]$product.id

    foreach ($name in @('company','brand','category','product')) {
        if ($ids[$name] -le 0) { throw "$name ID must be a positive integer." }
        $plural = @{company='companies';brand='brands';category='categories';product='products'}[$name]
        $found = Request GET "/api/$plural/$($ids[$name])" $null $admin 200
        if ($found.id -ne $ids[$name]) { throw "$name GET returned a different ID." }
    }
    if ($ids.company -notin $brand.companyIds -or $product.brandId -ne $ids.brand -or $product.categoryId -ne $ids.category) {
        throw 'Integer foreign keys were not saved.'
    }
    foreach ($name in @('company','brand','category','product')) {
        $plural = @{company='companies';brand='brands';category='categories';product='products'}[$name]
        $items = Request GET "/api/$plural" $null $admin 200
        if ($ids[$name] -notin $items.id) { throw "$name list omitted the created item." }
    }
    Request PUT "/api/companies/$($ids.company)" @{name="Updated Company-$suffix"} $admin 200 | Out-Null
    Request PUT "/api/brands/$($ids.brand)" @{name="Updated Brand-$suffix";companyId=$ids.company} $admin 200 | Out-Null
    Request PUT "/api/categories/$($ids.category)" @{name='Updated Category';slug="category-$suffix"} $admin 200 | Out-Null
    Request PUT "/api/products/$($ids.product)" @{name='Updated';slug="product-$suffix";brandId=$ids.brand;categoryId=$ids.category} $admin 200 | Out-Null
    Request DELETE "/api/products/$($ids.product)" $null $admin 204 | Out-Null
    Request DELETE "/api/brands/$($ids.brand)/companies/$($ids.company2)" $null $admin 204 | Out-Null
    Request DELETE "/api/brands/$($ids.brand)/companies/$($ids.company)" $null $admin 204 | Out-Null
    Request DELETE "/api/brands/$($ids.brand)" $null $admin 204 | Out-Null
    Request DELETE "/api/categories/$($ids.category)" $null $admin 204 | Out-Null
    Request DELETE "/api/companies/$($ids.company)" $null $admin 204 | Out-Null
    Request DELETE "/api/companies/$($ids.company2)" $null $admin 204 | Out-Null
    Write-Output 'PASS: integer catalog IDs, integer relationships, CRUD routes, and migrated database.'
}
finally {
    if ($ids.ContainsKey('brand')) {
        Execute 'DELETE FROM CompanyBrands WHERE BrandId=@id' $ids.brand ([System.Data.SqlDbType]::Int)
    }
    foreach ($name in @('product','brand','category','company','company2')) {
        if ($ids.ContainsKey($name)) {
            $table = @{product='Products';brand='Brands';category='Categories';company='Companies';company2='Companies'}[$name]
            Execute "DELETE FROM $table WHERE Id=@id" $ids[$name] ([System.Data.SqlDbType]::Int)
        }
    }
    if ($userId) { Execute 'DELETE FROM AspNetUserRoles WHERE UserId=@id; DELETE FROM AspNetUsers WHERE Id=@id' $userId ([System.Data.SqlDbType]::UniqueIdentifier) }
    $db.Dispose()
    $client.Dispose()
}
