# Addis Eats API — Logging and Privacy Policy

## Purpose

Application logs exist to support diagnosis, reliability, and security review. They are not a second copy of customer records. This policy applies to every controller, filter, middleware, and service.

## Required logging format

- Every application log call uses a stable message template with named placeholders.
- Never use string concatenation or interpolated strings as the message argument to an `ILogger` method.
- Prefer stable identifiers and counts: `OrderId`, `RestaurantId`, `MenuItemId`, `ItemCount`, `StatusCode`, and `ElapsedMilliseconds`.
- Keep log levels purposeful: `Debug` for diagnostic detail, `Information` for normal business events, `Warning` for rejected or unusual requests, and `Error` for unexpected failures.
- `appsettings.json` sets `AddisEats.Api` to `Debug`, `Microsoft` to `Warning`, and `Microsoft.EntityFrameworkCore` to `Warning`.

## Never log

No log line, structured property, exception message, scope, or formatted value may contain:

- A full or partial customer mobile/phone number.
- A person's name, email, street address, apartment/unit, or precise delivery instructions.
- API keys, bearer tokens, passwords, cookies, authorization headers, or other credentials.
- Request or response bodies, serialized DTOs, or raw form/query values that may contain personal data.
- Raw URL paths or query strings where route values could contain identifiers or secrets.

The audit filter records action names and safe summaries only. It redacts sensitive argument names, logs string lengths rather than values, and does not serialize complex DTOs or call arbitrary `ToString()` methods. Request timing logs use the route template rather than the raw path. Exception middleware logs the exception type, not the exception object or its message.

## Correlation IDs

`CorrelationIdMiddleware` accepts only 1–64 characters matching `[A-Za-z0-9._-]+`. Missing or unsafe values are replaced with a generated GUID. The value is stored in `HttpContext.TraceIdentifier`, returned in `X-Correlation-Id`, and added to the request logging scope. Console scopes are enabled so downstream service and filter logs inherit it. Request timing and exception logs also include the ID explicitly.

A correlation ID is an opaque diagnostic identifier, not an authentication credential. Do not put personal data or secrets in it.

## Review and retention

Review at least one hour of representative logs before release and whenever new log statements are added. Search for phone-number patterns, email addresses, street/address terms, authorization headers, API key names, token/password terms, raw JSON, and request-body dumps. Restrict access to logs and apply the organization's retention policy. Do not commit real production logs to source control.

## Safe examples

```csharp
_logger.LogInformation(
    "Created order {OrderId} for restaurant {RestaurantId} with {ItemCount} item line(s).",
    order.Id, restaurant.Id, itemCount);

_logger.LogWarning(
    "Order {OrderId} was not found; CorrelationId {CorrelationId}.",
    orderId, correlationId);
```

## Release checklist

- [ ] Every `ILogger` call uses a message template and named placeholders.
- [ ] No phone number, name, address, token, key, request body, or exception message appears in logs.
- [ ] All request-scoped application log lines contain the correlation ID scope or an explicit correlation ID property.
- [ ] The one-hour log review is completed and recorded in `postman-validation.md` or the release record.
