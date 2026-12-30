# Day 22 Exercises — Vertical Slices, Guards, Concurrency & Swagger

- **Slice 1 & Slice 2 Timing:** Building the first vertical slice (`Slots`) took longer because it established the shared `Result<T>`, `Error`, `Errors`, `PagedResult<T>`, store, and controller error mapping; building the second slice (`Appointments`) was noticeably faster because the shared contracts, store patterns, and error mapping were already in place.
- **Error Handling & Guards (`Common/`):** `Result<T>`, `Error`, `Errors`, and `PagedResult<T>` live in `Common/CommonContracts.cs`, and services return named `Errors.*` instances rather than ad-hoc string literals, ordered cheapest check first.
- **Concurrent Booking (`409 Conflict`):** Locking per `slotId` inside `TryMarkSlotBooked` ensures two concurrent booking attempts on the same open slot result in one `201 Created` and one `409 Conflict` (`ERR_CONFLICT`).
- **Controller Entity Audit:** Controllers reference only `Contracts` DTOs and `Common` types—no entity types (`User`, `TimeSlot`, `Appointment`, `ConsultationNote`) appear in controller signatures or bodies.
- **Swagger Response Types:** Every controller action declares `[ProducesResponseType(...)]` for all possible status codes so each appears in the generated OpenAPI/Swagger specification.
