# Day 21 — Domain Model, Workflow, Scope, Routes, Schema & 3-Day Plan

## 1. Domain Model (Six Sentences)
A community clinic in Addis Ababa manages walk-in and scheduled outpatient appointments across three roles: `Patient`, `Nurse`, and `Doctor`. Patients book open time slots, view their own appointments, and cancel upcoming ones before check-in. Nurses check patients in at arrival, record basic triage vitals, and move appointments to triage completion. Doctors review triaged patients, complete consultations, and record clinical visit notes. Each appointment belongs to one patient and one provider slot, while every clinical note belongs to exactly one completed appointment. Clinic staff see only assigned or clinic-scoped queue items within their role permissions, and patients only see their own records.

## 2. Workflow States, Legal Transitions & Hardest Problem
- **States:** `Booked` -> `CheckedIn` -> `Triaged` -> `Completed` (with `Cancelled` reachable from `Booked` or `CheckedIn` before `Completed`).
- **Legal transitions:**
  - `Booked -> CheckedIn` (by `Nurse` or `Doctor`)
  - `Booked -> Cancelled` (by `Patient` owner, `Nurse`, or `Doctor`)
  - `CheckedIn -> Triaged` (by `Nurse`)
  - `CheckedIn -> Cancelled` (by `Nurse` or `Doctor`)
  - `Triaged -> Completed` (by `Doctor`)
- **The hardest thing:** Enforcing atomic state transitions and preventing double-booking or conflicting status updates when two actors act near-simultaneously (such as a patient cancelling while a nurse checks in, or two patients booking the same slot). Optimistic concurrency tokens and explicit state-machine guards are needed so only one legal transition succeeds and stale writes fail cleanly with `409 Conflict`.

## 3. Counts Against Targets
- **Entities (4):** `User`, `TimeSlot`, `Appointment`, `ConsultationNote`
- **Roles (3):** `Patient`, `Nurse`, `Doctor`
- **Endpoints (8):** `POST /api/v1/slots`, `GET /api/v1/slots`, `POST /api/v1/appointments`, `GET /api/v1/appointments`, `PATCH /api/v1/appointments/{id}/status`, `POST /api/v1/appointments/{id}/note`, `GET /api/v1/appointments/{id}/note`, `DELETE /api/v1/slots/{id}`
- **Assessment:** All counts stay compact and within single-service scope; no item needs to be cut.

## 4. Scope Bands ("Will Not Have" & Defense)
- **Must Have:** Slot creation/listing, booking with double-book prevention, check-in/triage/completion workflow, patient cancellation before completion, consultation note creation/read, and role + ownership enforcement.
- **Should Have:** Filtered queue queries (`status`, `date`), clear `409` transition conflict messages, and deterministic DTO projections without entity leakage.
- **Could Have:** Doctor/nurse assignment notes on slots and basic summary count headers on list responses.
- **Won't Have:**
  1. Multi-branch hospital billing, insurance claims, and ETB invoicing
  2. Real-time WebSocket/SignalR push notifications and SMS/email gateways
  3. External lab/pharmacy integrations and automated reminder schedulers
- **Defense of one cut item:** Multi-branch billing and insurance claims are excluded because outpatient slot booking and clinical visit progression are the core workflow, and billing rules would add heavy financial edge cases without improving the booking-to-consultation state machine.

## 5. Complete Route Table
| Method & Path | Who May Call | Success | Possible Failures |
| :--- | :--- | :--- | :--- |
| `POST /api/v1/slots` | `Doctor` | `201 Created` | `401 Unauthorized`, `403 Forbidden`, `400 Bad Request`, `409 Conflict` |
| `GET /api/v1/slots` | `Patient`, `Nurse`, `Doctor` | `200 OK` | `401 Unauthorized`, `400 Bad Request` |
| `DELETE /api/v1/slots/{id}` | `Doctor` (slot owner) | `204 No Content` | `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict` |
| `POST /api/v1/appointments` | `Patient` | `201 Created` | `401 Unauthorized`, `403 Forbidden`, `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| `GET /api/v1/appointments` | `Patient` (own only), `Nurse`, `Doctor` | `200 OK` | `401 Unauthorized`, `400 Bad Request` |
| `PATCH /api/v1/appointments/{id}/status` | `Patient` (cancel own pre-check-in), `Nurse` (check-in/triage/cancel), `Doctor` (check-in/complete/cancel) | `200 OK` | `401 Unauthorized`, `403 Forbidden`, `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| `POST /api/v1/appointments/{id}/note` | `Doctor` | `201 Created` | `401 Unauthorized`, `403 Forbidden`, `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| `GET /api/v1/appointments/{id}/note` | `Patient` (own appointment), `Nurse`, `Doctor` | `200 OK` | `401 Unauthorized`, `403 Forbidden`, `404 Not Found` |

## 6. Six Design-Review Questions & Permission Matrix
- **Changes made after reviewing the six design questions:**
  1. *Unauthenticated access:* Confirmed every route requires authentication (`401` when missing/invalid token) rather than leaving slot/appointment endpoints public.
  2. *Cross-user / IDOR boundaries:* Tightened `GET /api/v1/appointments` so `Patient` only receives their own appointments and `GET /api/v1/appointments/{id}/note` checks appointment ownership (`403` when another patient requests it).
  3. *Illegal state skips:* Restricted `PATCH /api/v1/appointments/{id}/status` so `Patient` cannot jump straight to `Completed`, and `Nurse` cannot mark `Completed`.
  4. *Entity leakage:* Enforced explicit DTO projections on all responses so internal concurrency tokens and unrelated user fields are never returned.
  5. *Missing/not-found vs. forbidden order:* Checked resource existence (`404`) before ownership/transition checks (`403` / `409`) so nonexistent IDs consistently return `404`.
  6. *Idempotency & slot reuse:* Disallowed deleting booked slots (`409`) and blocked booking already-reserved slots (`409`).

| Action / Route | `Patient` | `Nurse` | `Doctor` |
| :--- | :---: | :---: | :---: |
| Create/delete own time slots | No (`403`) | No (`403`) | Yes (own slots) |
| List available slots | Yes | Yes | Yes |
| Book appointment in open slot | Yes | No (`403`) | No (`403`) |
| List appointments | Own only | Clinic queue | Clinic queue |
| Transition appointment status | Cancel own (`Booked`) | Check-in, Triage, Cancel | Check-in, Complete, Cancel |
| Write consultation note | No (`403`) | No (`403`) | Yes (`Completed` only) |
| Read consultation note | Own appointment only | Yes | Yes |

## 7. Data Model, Keys, Relationships & Invariants
- **Entities & Keys:**
  - `Users (Id [PK], Email [UQ], Role, DisplayName)`
  - `TimeSlots (Id [PK], DoctorUserId [FK -> Users.Id], StartsAtUtc, EndsAtUtc, IsBooked, RowVersion)`
  - `Appointments (Id [PK], PatientUserId [FK -> Users.Id], TimeSlotId [FK -> TimeSlots.Id, UQ], Status, RowVersion)`
  - `ConsultationNotes (Id [PK], AppointmentId [FK -> Appointments.Id, UQ], AuthorDoctorUserId [FK -> Users.Id], Summary, CreatedAtUtc)`
- **Relationships:** One `Doctor` (`User`) owns many `TimeSlots`; one `TimeSlot` has at most one `Appointment` (`1:0..1`); one `Patient` (`User`) books many `Appointments`; one `Appointment` has at most one `ConsultationNote` (`1:0..1`).
- **Three invariants that must always hold:**
  1. A `TimeSlot` can never be referenced by more than one active (`non-Cancelled`) `Appointment` (`UNIQUE` on `TimeSlotId` + concurrency check).
  2. A `ConsultationNote` can only exist for an `Appointment` in the `Completed` state (`AppointmentId` unique and parent state check).
  3. Every status change on `Appointment` must match a legal edge in the workflow state graph (`Booked -> CheckedIn -> Triaged -> Completed`, or `Cancelled` prior to `Completed`).

## 8. Three-Day Build Plan & Risk Register
- **Day 1 — Core Schema, Auth & Slot/Appointment Booking:** Define entities/relationships/invariants, set up authentication/role claims, and implement slot creation/listing and atomic appointment booking.
- **Day 2 — Workflow State Machine, Notes & Authorization Guards:** Implement status transition rules, `403`/`404`/`409` error handling, ownership checks on patient reads, and consultation note creation/retrieval.
- **Day 3 — DTO Hardening, Integration/Regression Tests & Polish:** Verify DTO-only responses, run end-to-end role and concurrency tests, and finalize documentation.
- **Risk Register (Drop First):**
  - *Concurrent booking / status race conditions* (High likelihood/impact) -> Mitigate with unique constraints + concurrency checks.
  - *Role/ownership bypass on appointment or note reads* (Medium likelihood, High impact) -> Mitigate with explicit policy/ownership checks and negative tests.
  - *Scope creep into billing, notifications, or external integrations* (High likelihood, Medium impact) -> **Drop first** if schedule tightens, as those features are already in "Won't Have" and non-essential to the core booking-to-consultation workflow.
