#!/usr/bin/env bash
set -euo pipefail
: "${BASE_URL:?Set BASE_URL (e.g., http://localhost:5000)}"
: "${TEST_PASSWORD:?Set TEST_PASSWORD in your environment}"

run_once() {
  npx newman run postman/day19-regression.postman_collection.json \
    -e postman/day19-environment.template.json \
    --env-var "baseUrl=${BASE_URL}" \
    --env-var "customerPassword=${TEST_PASSWORD}" \
    --env-var "secondCustomerPassword=${TEST_PASSWORD}" \
    -r cli,htmlextra \
    --reporter-htmlextra-export docs/day19-regression-report.html
}

run_once
run_once
