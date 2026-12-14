param([string]$BaseUrl = 'http://localhost:5188')
$ErrorActionPreference = 'Stop'
$doc = Invoke-RestMethod "$BaseUrl/openapi/v1.json"
$count = 0
$protectedCount = 0
foreach ($path in $doc.paths.psobject.Properties) {
    foreach ($entry in $path.Value.psobject.Properties | Where-Object Name -in @('get','post','put','delete')) {
        $operation = $entry.Value
        $count++
        if (!$operation.summary -or !$operation.description) { throw "Missing documentation: $($path.Name)" }
        if (($operation.summary + $operation.description) -match '[\u0600-\u06FF]') { throw "Non-English operation documentation: $($path.Name)" }
        if ('Accept-Language' -notin $operation.parameters.name) { throw 'Missing language parameter' }
        if ($operation.security) { $protectedCount++ }
        if ($operation.requestBody -and !$operation.requestBody.content.'application/json'.example) { throw 'Missing request example' }
        foreach ($response in $operation.responses.psobject.Properties | Where-Object Name -in @('200','201')) {
            if (!$response.Value.content.'application/json'.schema) { throw "Missing success schema: $($path.Name) $($entry.Name) $($response.Name)" }
        }
    }
}
if ($count -ne 49 -or $protectedCount -ne 44) { throw "Unexpected operations/security count: $count/$protectedCount" }
if ($doc.paths.'/api/auth/login'.post.security) { throw 'Login incorrectly requires authentication' }
if ($doc.components.securitySchemes.Bearer.scheme -ne 'bearer') { throw 'Missing Bearer scheme' }
if (!$doc.components.schemas.BrandRequest.properties.companyId.description) { throw 'Missing field description' }
foreach ($name in @('CompanyResponse','BrandResponse','CategoryResponse','ProductResponse')) {
    if ($doc.components.schemas.$name.properties.id.type -ne 'integer') { throw "$name must expose an integer ID" }
}
foreach ($path in @('/api/companies/{companyId}','/api/brands/{brandId}','/api/categories/{categoryId}','/api/products/{productId}')) {
    $idParameter = $doc.paths.$path.get.parameters | Where-Object { $_.in -eq 'path' }
    if ($idParameter.schema.type -ne 'integer') { throw "$path must use an integer path ID" }
}
if ($doc.info.title -match '[\u0600-\u06FF]') { throw 'Non-English Swagger title' }
if (($doc | ConvertTo-Json -Depth 100) -match '[\u0600-\u06FF]') { throw 'Arabic text remains in the OpenAPI document' }
if ((Invoke-WebRequest "$BaseUrl/swagger/index.html" -UseBasicParsing).StatusCode -ne 200) { throw 'Swagger UI unavailable' }
Write-Output 'PASS: English Swagger UI/OpenAPI, 49 documented endpoints, request examples, response schemas, field descriptions, language parameter and 44 protected operations.'
