#!/usr/bin/env sh
set -eu
BASE_URL="${1:-http://localhost:5080}"
mkdir -p docs
curl --fail --silent --show-error "$BASE_URL/swagger/v1/swagger.json" --output docs/openapi.json
printf 'OpenAPI document exported to docs/openapi.json\n'
