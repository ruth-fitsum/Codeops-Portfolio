# Day 21 Mini Project — Clinic Appointment & Consultation Design (`docs/DESIGN.md`)

## 1. Domain Model (Six Sentences)
A community clinic in Addis Ababa manages walk-in and scheduled outpatient appointments across three roles: `Patient`, `Nurse`, and `Doctor`. Patients book open time slots, view their own appointments, and cancel upcoming ones before check-in. Nurses check patients in at arrival, record basic triage vitals, and move appointments to triage completion. Doctors review triaged patients, complete consultations, and record clinical visit notes. Each appointment belongs to one patient and one provider slot, while every clinical note belongs to exactly one completed appointment. Clinic staff see only clinic-scoped queue items within their role permissions, and patients see only their own records.

## 2. Workflow States, Legal Transitions & Hardest Problem
- **States:** `Booked` -> `CheckedIn` -> `Triaged` -> `Completed` (with `Cancelled` allowed from `Booked` or `CheckedIn` prior to `Completed`).
- **Legal transitions:**
  - `Booked -> CheckedIn` (`Nurse` or `Doctor`)
  - `Booked -> Cancelled` (`Patient` owner, `Nurse`, or `Doctor`)
  - `CheckedIn -> Triaged` (`Nurse`)
  - `CheckedIn -> Cancelled` (`Nurse` or `Doctor`)
  - `Triaged -> Completed` (`Doctor`)
- **Hardest problem:** Preventing double-booking or conflicting status transitions when two requests race on the same slot or appointment (such as a patient cancelling while a nurse checks in). Atomic state checks and concurrency tokens are required so invalid/stale writes fail cleanly with `409 Conflict`.

## 3. Counts & Justification
- **Entities:** `4` (`User`, `TimeSlot`, `Appointment`, `ConsultationNote`)
- **Roles:** `3` (`Patient`, `Nurse`, `Doctor`)
- **Endpoints:** `8` routes across slots, appointments, and consultation notes
- **Justification:** Compact 4-entity, 3-role, 8-endpoint design that fits cleanly into a single service and a three-day build without extra scope.

## 4. Scope Bands
- **Must Have:** Slot creation/listing/deletion, slot booking with conflict prevention, appointment status workflow (`Booked`, `CheckedIn`, `Triaged`, `Completed`, `Cancelled`), consultation note creation/reading, and role/ownership checks.
- **Should Have:** Pagination parameters (`page`, `pageSize`) on list queries, clear error codes, and DTO projections without entity leakage.
- **Could Have:** Slot start/end filtering and basic audit timestamps on responses.
- **Won't Have:**
  1. Billing, ETB invoicing, and insurance claim settlement
  2. Real-time SignalR/WebSocket pushes and SMS/email gateways
  3. External lab/pharmacy integrations and automated appointment reminders
- **Defense of excluded feature:** Billing and insurance claims are excluded because outpatient scheduling and clinical visit progression are the core workflow, and financial rules add heavy accounting edge cases without improving state-machine correctness.

## 5. Route Table & Path Parameter Tampering Checks
Every route validates path parameters (`id` > 0 and matching route/body IDs where applicable; non-numeric or out-of-range IDs fail validation with `400` or `404` before mutation/authorization).

| Method & Path | Who | Success | Failure Codes | Path Param Tampering Check |
| :--- | :--- | :--- | :--- | :--- |
| `POST /api/v1/slots` | `Doctor` | `201 Created` | `ERR_UNAUTHORIZED`, `ERR_FORBIDDEN`, `ERR_VALIDATION`, `ERR_CONFLICT` | Body/slot window validated; no path ID tampering |
| `GET /api/v1/slots` | `Patient`, `Nurse`, `Doctor` | `200 OK` | `ERR_UNAUTHORIZED`, `ERR_VALIDATION` | Query paging (`page`, `pageSize`) validated; no path ID |
| `DELETE /api/v1/slots/{id}` | `Doctor` (owner) | `204 No Content` | `ERR_UNAUTHORIZED`, `ERR_FORBIDDEN`, `ERR_NOT_FOUND`, `ERR_CONFLICT` | `{id}` must be positive integer; checked for existence (`ERR_NOT_FOUND`) and ownership (`ERR_FORBIDDEN`) |
| `POST /api/v1/appointments` | `Patient` | `201 Created` | `ERR_UNAUTHORIZED`, `ERR_FORBIDDEN`, `ERR_VALIDATION`, `ERR_NOT_FOUND`, `ERR_CONFLICT` | Target `slotId` validated for existence (`ERR_NOT_FOUND`) and availability (`ERR_CONFLICT`) |
| `GET /api/v1/appointments` | `Patient` (own), `Nurse`, `Doctor` | `200 OK` | `ERR_UNAUTHORIZED`, `ERR_VALIDATION` | Query paging validated; `Patient` scope restricted to own records |
| `PATCH /api/v1/appointments/{id}/status` | `Patient` (own cancel), `Nurse`, `Doctor` | `200 OK` | `ERR_UNAUTHORIZED`, `ERR_FORBIDDEN`, `ERR_VALIDATION`, `ERR_NOT_FOUND`, `ERR_CONFLICT` | `{id}` must be positive integer; checked for existence (`ERR_NOT_FOUND`), role/owner (`ERR_FORBIDDEN`), and legal transition (`ERR_CONFLICT`) |
| `POST /api/v1/appointments/{id}/note` | `Doctor` | `201 Created` | `ERR_UNAUTHORIZED`, `ERR_FORBIDDEN`, `ERR_VALIDATION`, `ERR_NOT_FOUND`, `ERR_CONFLICT` | `{id}` must be positive integer; verified against existing completed appointment |
| `GET /api/v1/appointments/{id}/note` | `Patient` (own), `Nurse`, `Doctor` | `200 OK` | `ERR_UNAUTHORIZED`, `ERR_FORBIDDEN`, `ERR_NOT_FOUND` | `{id}` must be positive integer; checked for existence (`ERR_NOT_FOUND`) and owner/role (`ERR_FORBIDDEN`) |

## 6. Error Code Catalogue
| Error Code | HTTP Status | Meaning |
| :--- | :---: | :--- |
| `ERR_UNAUTHORIZED` | `401` | Missing, expired, or invalid authentication credentials |
| `ERR_FORBIDDEN` | `403` | Caller lacks required role or resource ownership |
| `ERR_VALIDATION` | `400` | Invalid request body, query/paging parameters, or malformed path identifier |
| `ERR_NOT_FOUND` | `404` | Requested slot, appointment, or consultation note does not exist |
| `ERR_CONFLICT` | `409` | Double-booked slot, illegal workflow state transition, or concurrency conflict |

## 7. Permission Matrix (Derived from Route Table)
| Capability | `Patient` | `Nurse` | `Doctor` |
| :--- | :---: | :---: | :---: |
| `POST /api/v1/slots` | `ERR_FORBIDDEN` | `ERR_FORBIDDEN` | Allowed (`201`) |
| `GET /api/v1/slots` | Allowed (`200`) | Allowed (`200`) | Allowed (`200`) |
| `DELETE /api/v1/slots/{id}` | `ERR_FORBIDDEN` | `ERR_FORBIDDEN` | Allowed for own slot (`204`) |
| `POST /api/v1/appointments` | Allowed (`201`) | `ERR_FORBIDDEN` | `ERR_FORBIDDEN` |
| `GET /api/v1/appointments` | Allowed (own only) | Allowed (`200`) | Allowed (`200`) |
| `PATCH /api/v1/appointments/{id}/status` | Allowed (cancel own `Booked`) | Allowed (`200`) | Allowed (`200`) |
| `POST /api/v1/appointments/{id}/note` | `ERR_FORBIDDEN` | `ERR_FORBIDDEN` | Allowed (`201`) |
| `GET /api/v1/appointments/{id}/note` | Allowed (own appt) | Allowed (`200`) | Allowed (`200`) |

## 8. Data Model, Keys, Relationships, Invariants & Repository Interface
- **Entities & Keys (no entity holds a collection navigation property):**
  - `User (int Id [PK], string Email [UQ], string Role, string DisplayName)`
  - `TimeSlot (int Id [PK], int DoctorUserId [FK -> User.Id], DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, bool IsBooked, byte[] RowVersion)`
  - `Appointment (int Id [PK], int PatientUserId [FK -> User.Id], int TimeSlotId [FK -> TimeSlot.Id, UQ], string Status, byte[] RowVersion)`
  - `ConsultationNote (int Id [PK], int AppointmentId [FK -> Appointment.Id, UQ], int AuthorDoctorUserId [FK -> User.Id], string Summary, DateTimeOffset CreatedAtUtc)`
- **Relationships:** `TimeSlot.DoctorUserId` references `User.Id`; `Appointment.PatientUserId` references `User.Id` and `Appointment.TimeSlotId` references `TimeSlot.Id` (`1:0..1`); `ConsultationNote.AppointmentId` references `Appointment.Id` (`1:0..1`) and `ConsultationNote.AuthorDoctorUserId` references `User.Id`.
- **Three Invariants:**
  1. A `TimeSlot` can have at most one active (`non-Cancelled`) `Appointment` (`TimeSlotId` unique + slot booking guard).
  2. A `ConsultationNote` can exist only for an `Appointment` in the `Completed` status (`AppointmentId` unique + completed-state guard).
  3. Every `Appointment` status change must follow an allowed edge in the workflow state graph.

## 9. Three-Day Build Plan & Risk Register
- **Build I (Day 1):** Domain models, repository interface with paging, database/store setup, and slot + appointment booking endpoints.
- **Build II (Day 2):** State machine transition enforcement, consultation note endpoints, role/ownership guards, and `ERR_*` error mapping.
- **Build III (Day 3):** Path parameter validation, DTO-only responses, concurrency/permission tests, and final verification.
- **Risk Register:**
  - *Race conditions on booking/status transitions* -> Enforce unique constraints and concurrency checks (`ERR_CONFLICT`).
  - *Cross-patient access to appointments or consultation notes* -> Enforce ownership checks and return `ERR_FORBIDDEN`.
  - *Scope expansion into billing/notifications/integrations* -> Excluded in scope ("Won't Have") and first to stay out if schedule tightens.
