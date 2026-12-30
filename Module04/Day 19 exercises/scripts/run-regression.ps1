$ErrorActionPreference = "Stop"
if (-not $env:TEST_PASSWORD) {
  throw "TEST_PASSWORD environment variable must be set."
}

npx newman run postman/regression.postman_collection.json `
  -e postman/local.postman_environment.json `
  --env-var "customerPassword=$env:TEST_PASSWORD" `
  --env-var "secondCustomerPassword=$env:TEST_PASSWORD" `
  -r cli,htmlextra `
  --reporter-htmlextra-export docs/regression-report.html
