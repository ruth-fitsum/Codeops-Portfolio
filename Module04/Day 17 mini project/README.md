# Day 17 Mini Project — Resilient Complaint Classification

## Overview
Adds complaint classification to `POST /api/v1/orders/{id}/complaints` so classifications enrich internal triage when valid and remain invisible when disabled, invalid, or failing:
- The complaint is persisted and `201 Created` is returned immediately before any AI model call runs in the background.
- `IAiClient` is backed by a typed `HttpClient` with an explicit timeout (`10` seconds), `temperature = 0.0`, an explicit `maxTokens` budget, and `Ai:ApiKey` loaded from configuration / .NET User Secrets (never in repository source or `appsettings.json`).
- Personal data (phone numbers, email addresses, street/area details) is stripped before constructing the classification input, and the prompt text is never written to logs (only token counts and operational metadata).
- Four validation steps reject or coerce unusable model output (code fences, prose preambles, malformed JSON, out-of-range confidence, or invented categories) into `Other` without throwing exceptions or trusting raw model output for decisions.
- Results are cached by SHA-256 content hash, and failed/unusable results are never cached.
- Setting `Ai:Enabled = false` disables every AI call while keeping complaint acceptance and customer-facing responses unchanged.
