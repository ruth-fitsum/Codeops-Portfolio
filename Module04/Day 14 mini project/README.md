# Day 14 Mini Project — Public Menu Photo & Private Delivery Confirmation Uploads

## Included Files
- `Program.cs` — Route table endpoints, resource authorization wiring, and `Cache-Control` headers.
- `Contracts/UploadContracts.cs` — `IFileStorage`, categories, result records, and `UploadOutcome<T>`.
- `Storage/LocalFileStorage.cs` — Scoped `IFileStorage` implementation with size, extension, content-type, and magic-byte signature validation, stream rewinding, GUID filenames, path traversal guards, and replacement cleanup.
- `Authorization/ResourceAuthorization.cs` — Resource-based authorization handlers for menu photos and delivery confirmations.
- `appsettings.json` — External storage root configuration (`RootPath` outside `wwwroot` and Git).
