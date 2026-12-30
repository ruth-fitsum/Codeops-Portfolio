# Error Code Catalogue

| Error Code | Category | Meaning / Handling |
| :--- | :--- | :--- |
| `AI_DISABLED` | AI Classification | Feature flag `Ai:Enabled` is off; AI classification is skipped and complaint defaults to `Other` invisibly. |
| `AI_TIMEOUT` | AI Classification | Typed `HttpClient` timed out; never cached, defaults to `Other`. |
| `AI_RESPONSE_INVALID` | AI Classification | Model output failed format/JSON/schema/confidence validation; coerced safely to `Other` and never cached. |
| `AI_CATEGORY_COERCED` | AI Classification | Model returned an unknown or invented category; coerced to `Other` rather than raising an exception. |
| `AI_PROVIDER_ERROR` | AI Classification | Upstream AI call failed; never cached, defaults to `Other`. |
