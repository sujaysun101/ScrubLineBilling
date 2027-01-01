# Sieve *(formerly `ScrubLineBilling`)*

> **⚠️ SYNTHETIC DATA ONLY:** This repository is a medical-billing / RCM claim-scrubber prototype built exclusively for synthetic or fully de-identified datasets. Do **not** upload live Protected Health Information (PHI) or real patient records.

## Architecture (V2)

| Layer | Technology | Location |
|---|---|---|
| **Claim Scrubber Engine** | C# / .NET 10 (duplicate-guard & timely-filing checks) | `services/scrub/` |
| **Database** | Standalone PostgreSQL 17 (synthetic schema) | `db/schema.sql` |
| **RCM Utilities** | Python 3.13 (`ar_guard`, `denial_classifier`, `eligibility_check`, `scrub`) | `tools/` |
| **Backend & Web UI** | Backend service + Next.js frontend | `backend/`, `src/` |
| **Infra & Monitoring** | Terraform, Prometheus config, k6 smoke test | `infra/`, `monitoring/`, `loadtest/` |

## Verification

```bash
dotnet run --project services/scrub/Sieve.Scrub.csproj
```
