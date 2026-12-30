#!/usr/bin/env bash
set -euo pipefail
: "${TEST_PASSWORD:?TEST_PASSWORD environment variable must be set}"

npx newman run postman/regression.postman_collection.json \
  -e postman/local.postman_environment.json \
  --env-var "customerPassword=${TEST_PASSWORD}" \
  --env-var "secondCustomerPassword=${TEST_PASSWORD}" \
  -r cli,htmlextra \
  --reporter-htmlextra-export docs/regression-report.html
