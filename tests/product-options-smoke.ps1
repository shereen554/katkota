param([string]$BaseUrl = 'http://localhost:5190')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = [System.Net.Http.HttpClient]::new()
$settings = Get-Content (Join-Path $PSScriptRoot '../src/Ecommerce.API/appsettings.json') -Raw | ConvertFrom-Json
$db = [System.Data.SqlClient.SqlConnection]::new($settings.ConnectionStrings.DefaultConnection)
$db.Open()
$suffix = [guid]::NewGuid().ToString('N')
$password = 'TestAa1!' + $suffix
$created = @{}

function Request($method, $path, $body, $token, $expected) {
    $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), "$BaseUrl$path")
    $request.Headers.Add('Accept-Language', 'en')
    if ($token) { $request.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $token) }
    if ($null -ne $body) { $request.Content = [System.Net.Http.StringContent]::new(($body | ConvertTo-Json -Depth 8), [Text.Encoding]::UTF8, 'application/json') }
    $response = $client.SendAsync($request).GetAwaiter().GetResult()
    $content = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $request.Dispose()
    if ([int]$response.StatusCode -ne $expected) { throw "$method $path expected $expected, got $([int]$response.StatusCode): $content" }
    $response.Dispose()
    if ($content) { return $content | ConvertFrom-Json }
}

function Execute($sql, [guid]$id) {
    $command = $db.CreateCommand()
    $command.CommandText = $sql
    $command.Parameters.Add('@id', [System.Data.SqlDbType]::UniqueIdentifier).Value = $id
    $command.ExecuteNonQuery() | Out-Null
    $command.Dispose()
}

try {
    Request GET /api/attributes $null $null 401 | Out-Null
    $user = Request POST /api/auth/register @{ fullName='Option test'; email="options-$suffix@example.invalid"; password=$password; confirmPassword=$password } $null 201
    $created.user = [guid]$user.id
    Execute "INSERT INTO AspNetUserRoles(UserId, RoleId) SELECT @id, Id FROM AspNetRoles WHERE NormalizedName='ADMIN'" $created.user
    $token = (Request POST /api/auth/login @{ email="options-$suffix@example.invalid"; password=$password } $null 200).accessToken

    $company = Request POST /api/companies @{ name="Company-$suffix"; isActive=$true } $token 201
    $created.company = $company.id
    $brand = Request POST /api/brands @{ name="Brand-$suffix"; companyId=$company.id; isActive=$true } $token 201
    $created.brand = $brand.id
    $category = Request POST /api/categories @{ name="Category-$suffix"; slug="category-$suffix"; isActive=$true } $token 201
    $created.category = $category.id
    $product = Request POST /api/products @{ name="Product-$suffix"; slug="product-$suffix"; brandId=$brand.id; categoryId=$category.id; isActive=$true } $token 201
    $created.product = $product.id

    $attribute = Request POST /api/attributes @{ name="Color-$suffix"; displayName='Color'; isActive=$true } $token 201
    $created.attribute = [guid]$attribute.id
    Request POST /api/attributes @{ name="Color-$suffix"; isActive=$true } $token 409 | Out-Null
    $red = Request POST "/api/attributes/$($attribute.id)/values" @{ value='Red'; sortOrder=1 } $token 201
    $created.red = [guid]$red.id
    $blue = Request POST "/api/attributes/$($attribute.id)/values" @{ value='Blue'; sortOrder=2 } $token 201
    $created.blue = [guid]$blue.id
    Request POST "/api/attributes/$($attribute.id)/values" @{ value='Red'; sortOrder=3 } $token 409 | Out-Null

    $variant = Request POST "/api/products/$($product.id)/variants" @{ sku="SKU-$suffix"; isActive=$true; attributeValueIds=@($red.id) } $token 201
    $created.variant = [guid]$variant.id
    if ($variant.options.Count -ne 1 -or $variant.options[0].value -ne 'Red') { throw 'Variant option was not returned.' }
    Request POST "/api/products/$($product.id)/variants" @{ sku="SKU2-$suffix"; attributeValueIds=@($red.id) } $token 409 | Out-Null
    Request POST "/api/products/$($product.id)/variants" @{ sku="SKU2-$suffix"; attributeValueIds=@($red.id,$blue.id) } $token 400 | Out-Null
    Request DELETE "/api/attributes/$($attribute.id)/values/$($red.id)" $null $token 409 | Out-Null

    $updated = Request PUT "/api/products/$($product.id)/variants/$($variant.id)" @{ sku="SKU-$suffix"; isActive=$true; attributeValueIds=@($blue.id) } $token 200
    if ($updated.options.Count -ne 1 -or $updated.options[0].value -ne 'Blue') { throw 'Variant option update failed.' }
    $listed = Request GET "/api/products/$($product.id)/variants" $null $token 200
    if ($listed.Count -ne 1 -or $listed[0].sku -ne "SKU-$suffix" -or $null -ne $listed[0].price) { throw 'Variant list failed.' }
    Request DELETE "/api/products/$($product.id)/variants/$($variant.id)" $null $token 204 | Out-Null
    Request DELETE "/api/attributes/$($attribute.id)/values/$($red.id)" $null $token 204 | Out-Null
    Request DELETE "/api/attributes/$($attribute.id)/values/$($blue.id)" $null $token 204 | Out-Null
    Request DELETE "/api/attributes/$($attribute.id)" $null $token 204 | Out-Null
    Write-Output 'PASS: attribute/value CRUD, variant selection, duplicate rejection, update, authorization, and deletion rules.'
} finally {
    if ($created.variant) { Execute 'DELETE FROM VariantAttributeValues WHERE ProductVariantId=@id; DELETE FROM ProductVariants WHERE Id=@id' $created.variant }
    if ($created.red) { Execute 'DELETE FROM AttributeValues WHERE Id=@id' $created.red }
    if ($created.blue) { Execute 'DELETE FROM AttributeValues WHERE Id=@id' $created.blue }
    if ($created.attribute) { Execute 'DELETE FROM AttributeDefinitions WHERE Id=@id' $created.attribute }
    if ($created.product) { $command=$db.CreateCommand(); $command.CommandText='DELETE FROM Products WHERE Id=@id'; $command.Parameters.Add('@id',[System.Data.SqlDbType]::Int).Value=$created.product; $command.ExecuteNonQuery() | Out-Null; $command.Dispose() }
    if ($created.brand) { $command=$db.CreateCommand(); $command.CommandText='DELETE FROM Brands WHERE Id=@id'; $command.Parameters.Add('@id',[System.Data.SqlDbType]::Int).Value=$created.brand; $command.ExecuteNonQuery() | Out-Null; $command.Dispose() }
    if ($created.category) { $command=$db.CreateCommand(); $command.CommandText='DELETE FROM Categories WHERE Id=@id'; $command.Parameters.Add('@id',[System.Data.SqlDbType]::Int).Value=$created.category; $command.ExecuteNonQuery() | Out-Null; $command.Dispose() }
    if ($created.company) { $command=$db.CreateCommand(); $command.CommandText='DELETE FROM Companies WHERE Id=@id'; $command.Parameters.Add('@id',[System.Data.SqlDbType]::Int).Value=$created.company; $command.ExecuteNonQuery() | Out-Null; $command.Dispose() }
    if ($created.user) { Execute 'DELETE FROM AspNetUserTokens WHERE UserId=@id; DELETE FROM AspNetUserRoles WHERE UserId=@id; DELETE FROM AspNetUsers WHERE Id=@id' $created.user }
    $db.Dispose()
    $client.Dispose()
}
