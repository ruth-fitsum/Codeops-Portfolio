param(
    [string]$BaseUrl = "http://localhost:5080"
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path "docs" | Out-Null
Invoke-WebRequest -Uri "$BaseUrl/swagger/v1/swagger.json" -OutFile "docs/openapi.json"
Write-Host "OpenAPI document exported to docs/openapi.json"
