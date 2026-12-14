param(
    [string]$BaseUrl = 'http://127.0.0.1:5188',
    [string]$DemoPassword = 'DemoAa1234!'
)
$ErrorActionPreference = 'Stop'

function Call($method, $path, $body, $token, $expected) {
    $headers = @{ 'Accept-Language' = 'en' }
    if ($token) { $headers.Authorization = "Bearer $token" }
    $parameters = @{ Method = $method; Uri = "$BaseUrl$path"; Headers = $headers; SkipHttpErrorCheck = $true }
    if ($null -ne $body) {
        $parameters.Body = $body | ConvertTo-Json -Depth 5
        $parameters.ContentType = 'application/json'
    }
    $response = Invoke-WebRequest @parameters
    if ([int]$response.StatusCode -ne $expected) {
        throw "$method $path expected $expected, got $($response.StatusCode): $($response.Content)"
    }
    if ($response.Content) { return $response.Content | ConvertFrom-Json }
}

function Login($email) {
    (Call POST '/api/auth/login' @{ email = $email; password = $DemoPassword } $null 200).accessToken
}

$admin = Login 'demo-admin@example.com'
$north = Login 'demo-north@example.com'
$south = Login 'demo-south@example.com'
$customer = Login 'demo-customer@example.com'
$companies = Call GET '/api/companies' $null $admin 200
$northId = ($companies | Where-Object name -eq 'Demo North Company').id
$southId = ($companies | Where-Object name -eq 'Demo South Company').id
if (!$northId -or !$southId) { throw 'Demo companies missing.' }

$brands = Call GET "/api/companies/$northId/brands" $null $north 200
$brand = $brands | Where-Object name -eq 'Demo Shared Brand' | Select-Object -First 1
if (!$brand -or $northId -notin $brand.companyIds -or $southId -notin $brand.companyIds) {
    throw 'Shared Brand links missing.'
}
Call GET "/api/companies/$southId/brands" $null $north 403 | Out-Null
Call GET "/api/companies/$northId/brands" $null $customer 403 | Out-Null
Call POST "/api/companies/$northId/brands" @{name=' demo shared brand '} $north 200 | Out-Null

$products = Call GET '/api/products' $null $admin 200
$product = $products | Where-Object slug -eq 'demo-phone' | Select-Object -First 1
if (!$product) { throw 'Demo product missing.' }
$northOffer = Call GET "/api/companies/$northId/products/$($product.id)/offers" $null $north 200
$southOffer = Call GET "/api/companies/$southId/products/$($product.id)/offers" $null $south 200
if ($northOffer[0].price -ne 100 -or $southOffer[0].price -ne 120) {
    throw 'Company-specific prices missing.'
}
$variantId = $northOffer[0].productVariantId
$offerPath = "/api/companies/$northId/products/$($product.id)/offers/$variantId"
try {
    $updated = Call PUT $offerPath @{price=101;stockQuantity=10;isActive=$true} $north 200
    if ($updated.price -ne 101) { throw 'Company offer update failed.' }
    $southStill = Call GET "/api/companies/$southId/products/$($product.id)/offers" $null $south 200
    if ($southStill[0].price -ne 120) { throw 'Updating one company changed another company price.' }
}
finally {
    Call PUT $offerPath @{price=100;stockQuantity=10;isActive=$true} $north 200 | Out-Null
}
Call GET "/api/companies/$southId/products/$($product.id)/offers" $null $north 403 | Out-Null
$storefront = Call GET '/api/storefront/products' $null $null 200
$phone = $storefront | Where-Object slug -eq 'demo-phone' | Select-Object -First 1
$charger = $storefront | Where-Object slug -eq 'demo-generic-charger' | Select-Object -First 1
if (!$phone -or $phone.brandName -ne 'Demo Shared Brand' -or !$charger -or $null -ne $charger.brandName) {
    throw 'Customer catalog Brand display is incorrect.'
}
if (@($charger.variants[0].offers).Count -ne 2 -or
    $charger.variants[0].offers[0].companyName -ne 'Demo North Company' -or
    $charger.variants[0].offers[1].companyName -ne 'Demo South Company') {
    throw 'Customer catalog Company offers are incorrect.'
}
Call GET "/api/storefront/products/$($charger.id)" $null $null 200 | Out-Null
# Company discounts: the Company enters the new price, the system calculates the percentage.
Call PUT $offerPath @{price=100;stockQuantity=10;discountPrice=100} $north 400 | Out-Null
Call PUT $offerPath @{price=100;stockQuantity=10;discountEndsAt='2030-01-01T00:00:00Z'} $north 400 | Out-Null
Call PUT $offerPath @{price=100;stockQuantity=10;discountPrice=80;discountEndsAt='2020-01-01T00:00:00Z'} $north 400 | Out-Null
Call PUT "/api/companies/$southId/products/$($product.id)/offers/$variantId" @{price=100;stockQuantity=10;discountPrice=80} $north 403 | Out-Null
try {
    $discounted = Call PUT $offerPath @{price=100;stockQuantity=10;discountPrice=80} $north 200
    if ($discounted.discountPercent -ne 20 -or !$discounted.isDiscountActive -or $discounted.effectivePrice -ne 80) {
        throw 'Company discount was not calculated.'
    }
    $phoneDetails = Call GET "/api/storefront/products/$($product.id)" $null $null 200
    $northView = $phoneDetails.variants[0].offers | Where-Object companyId -eq $northId
    if ($northView.price -ne 80 -or $northView.originalPrice -ne 100 -or $northView.discountPercent -ne 20 -or
        $phoneDetails.startingPrice -ne 80 -or $phoneDetails.startingOriginalPrice -ne 100) {
        throw 'Storefront discount display is incorrect.'
    }
    Call PUT $offerPath @{price=100;stockQuantity=10;discountPrice=80;discountStartsAt='2030-01-01T00:00:00Z'} $north 200 | Out-Null
    $future = Call GET "/api/storefront/products/$($product.id)" $null $null 200
    if ($future.startingPrice -ne 100 -or $null -ne $future.startingOriginalPrice) { throw 'A future discount is already applied.' }
}
finally {
    Call PUT $offerPath @{price=100;stockQuantity=10;isActive=$true} $north 200 | Out-Null
}

# Storefront filters are optional and independent; several filters must all match.
$byBrand = Call GET "/api/storefront/products?brandId=$($phone.brandId)" $null $null 200
if (@($byBrand | Where-Object slug -eq 'demo-generic-charger').Count -ne 0 -or
    @($byBrand | Where-Object slug -eq 'demo-phone').Count -ne 1) { throw 'Brand filter is incorrect.' }
$byCategory = Call GET "/api/storefront/products?categoryId=$($phone.categoryId)&companyId=$northId" $null $null 200
if (@($byCategory | Where-Object slug -eq 'demo-phone').Count -ne 1) { throw 'Category/Company filter is incorrect.' }
$none = Call GET '/api/storefront/products?companyId=2147483647' $null $null 200
if (@($none).Count -ne 0) { throw 'Unknown Company filter returned products.' }
Call GET '/api/storefront/products?brandId=0' $null $null 400 | Out-Null
Write-Output 'PASS: company access isolation, shared Brand, company prices, discounts, and storefront filters.'

