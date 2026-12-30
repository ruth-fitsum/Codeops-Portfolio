# Day 19 Mini Project — Committed API Regression Suite

## Run Command (Twice in a Row, Untouched DB)
```bash
export TEST_PASSWORD='YourLocalTestPassword123!'
npx newman run postman/day19-regression.postman_collection.json -e postman/day19-environment.template.json --env-var "customerPassword=$TEST_PASSWORD" --env-var "secondCustomerPassword=$TEST_PASSWORD" -r cli,htmlextra --reporter-htmlextra-export docs/day19-regression-report.html && \
npx newman run postman/day19-regression.postman_collection.json -e postman/day19-environment.template.json --env-var "customerPassword=$TEST_PASSWORD" --env-var "secondCustomerPassword=$TEST_PASSWORD" -r cli,htmlextra --reporter-htmlextra-export docs/day19-regression-report.html
```

## Suite Guarantees
- **No hard-coded secrets or hostnames:** All requests use `{{baseUrl}}`, `{{accessToken}}`, `{{secondAccessToken}}`, and runtime environment variables (`customerPassword`, `secondCustomerPassword`).
- **Repeatable twice in a row with no DB resets:** Pre-request scripts synthesize unique test user emails per run (`run-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`) and capture fresh tokens and order IDs.
- **Status assertions on every request:** Every request has an explicit `pm.test` status assertion.
- **Strict DTO schemas (`additionalProperties: false`) on list endpoints:** Both `GET /api/v1/orders` and `GET /api/v1/menus` assert `additionalProperties: false`, so returning a database entity with extra fields fails the test and causes Newman to exit non-zero.
- **Explicit cross-account `403` check:** A second customer reading the first customer's order explicitly asserts `pm.response.code === 403`.
- **Committed HTML report:** Exported to `docs/day19-regression-report.html`.
