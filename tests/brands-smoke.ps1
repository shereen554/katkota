param([string]$BaseUrl = 'http://localhost:5188')
# Catalog CRUD and integer IDs are covered by the shared end-to-end smoke test.
& (Join-Path $PSScriptRoot 'catalog-integer-ids-smoke.ps1') -BaseUrl $BaseUrl
