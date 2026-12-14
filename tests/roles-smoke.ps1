param([string]$BaseUrl = 'http://localhost:5188')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = [System.Net.Http.HttpClient]::new()
$settings = Get-Content (Join-Path $PSScriptRoot '../src/Ecommerce.API/appsettings.json') -Raw | ConvertFrom-Json
$db = [System.Data.SqlClient.SqlConnection]::new($settings.ConnectionStrings.DefaultConnection)
$db.Open()
$testUsers = [System.Collections.Generic.List[guid]]::new()
$testRoles = [System.Collections.Generic.List[guid]]::new()
$suffix = [guid]::NewGuid().ToString('N')
$password = 'TestAa1!' + [guid]::NewGuid().ToString('N')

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
function Execute($sql, [guid]$id) {
    $command = $db.CreateCommand()
    $command.CommandText = $sql
    $command.Parameters.Add('@id', [System.Data.SqlDbType]::UniqueIdentifier).Value = $id
    $command.ExecuteNonQuery() | Out-Null
    $command.Dispose()
}
try {
    Request GET /api/roles $null $null 401 | Out-Null
    foreach ($kind in @('admin', 'customer')) {
        $email = "roles-$kind-$suffix@example.invalid"
        $created = Request POST /api/auth/register @{ fullName='Roles smoke test'; email=$email; password=$password; confirmPassword=$password } $null 201
        $testUsers.Add([guid]$created.id)
        if ($created.roles.Count -ne 1 -or $created.roles[0] -ne 'Customer') { throw 'Registration must assign only Customer.' }
        if ($kind -eq 'admin') {
            # Bootstrap only this disposable test account, never a real user.
            Execute "INSERT INTO AspNetUserRoles(UserId, RoleId) SELECT @id, Id FROM AspNetRoles WHERE NormalizedName='ADMIN'" $created.id
            $adminLogin = Request POST /api/auth/login @{ email=$email; password=$password } $null 200
            $admin = $adminLogin.accessToken
            if ($admin.Split('.').Count -ne 3) { throw 'Access token must be a JWT.' }
            $refreshed = Request POST /api/auth/refresh @{ refreshToken=$adminLogin.refreshToken } $null 200
            if ($refreshed.accessToken.Split('.').Count -ne 3) { throw 'Refreshed access token must be a JWT.' }
            Request POST /api/auth/refresh @{ refreshToken=$adminLogin.refreshToken } $null 401 | Out-Null
            $parts = $admin.Split('.')
            $parts[2] = $(if ($parts[2][0] -eq 'A') { 'B' } else { 'A' }) + $parts[2].Substring(1)
            Request GET /api/roles $null ($parts -join '.') 401 | Out-Null
            $admin = $refreshed.accessToken
        } else {
            $customerId = $created.id
            $customerEmail = $email
            $customer = (Request POST /api/auth/login @{ email=$email; password=$password } $null 200).accessToken
        }
    }
    Request GET /api/roles $null $customer 403 | Out-Null
    $all = Request GET /api/roles $null $admin 200
    $adminRole = $all | Where-Object name -eq Admin
    $customerRole = $all | Where-Object name -eq Customer
    Request PUT "/api/roles/$($adminRole.id)" @{ name='RenamedAdmin' } $admin 409 | Out-Null
    Request DELETE "/api/roles/$($customerRole.id)" $null $admin 409 | Out-Null
    Request POST /api/roles @{ name='   ' } $admin 400 | Out-Null
    $role = Request POST /api/roles @{ name="Tester-$suffix" } $admin 201
    $testRoles.Add([guid]$role.id)
    Request POST /api/roles @{ name="tester-$suffix" } $admin 409 | Out-Null
    Request GET "/api/roles/$($role.id)" $null $admin 200 | Out-Null
    Request PUT "/api/roles/$($role.id)" @{ name="Updated-$suffix" } $admin 200 | Out-Null
    Request PUT "/api/users/$customerId/roles/$($role.id)" $null $admin 204 | Out-Null
    Request PUT "/api/users/$customerId/roles/$($role.id)" $null $admin 204 | Out-Null
    $memberships = Request GET "/api/users/$customerId/roles" $null $admin 200
    if ($role.id -notin $memberships.id) { throw 'Assigned role was not returned.' }
    Request DELETE "/api/roles/$($role.id)" $null $admin 409 | Out-Null
    Request DELETE "/api/users/$customerId/roles/$($role.id)" $null $admin 204 | Out-Null
    Request DELETE "/api/users/$customerId/roles/$($role.id)" $null $admin 204 | Out-Null
    Request DELETE "/api/roles/$($role.id)" $null $admin 204 | Out-Null
    Request GET "/api/roles/$($role.id)" $null $admin 404 | Out-Null
    Request PUT "/api/users/$customerId/roles/$($adminRole.id)" $null $admin 204 | Out-Null
    $promoted = (Request POST /api/auth/login @{ email=$customerEmail; password=$password } $null 200).accessToken
    Request GET /api/roles $null $promoted 200 | Out-Null
    Request DELETE "/api/users/$customerId/roles/$($adminRole.id)" $null $admin 204 | Out-Null
    Request GET /api/roles $null $promoted 403 | Out-Null
    Write-Output 'PASS: registration role, authentication, authorization, CRUD, duplicate/blank names, protected roles, assignments, idempotency, and stale Admin token rejection.'
} finally {
    foreach ($id in $testUsers) { Execute 'DELETE FROM AspNetUserRoles WHERE UserId=@id; DELETE FROM AspNetUsers WHERE Id=@id' $id }
    foreach ($id in $testRoles) { Execute 'DELETE FROM AspNetRoles WHERE Id=@id' $id }
    $db.Dispose()
    $client.Dispose()
}
