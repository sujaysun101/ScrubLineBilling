# ScrubLine Billing backend

First slice of the ScrubLineBilling rewrite (Dec 18 stack audit, section
4.21): C# on .NET 10, ASP.NET Core with a Blazor Server UI, EF Core over
Postgres. The Next.js app stays as it is; this backend goes in beside it
under `backend/`.

**Data honesty rule (hard): this system works on synthetic or
de-identified data only. It does not handle PHI and makes no HIPAA claims,
until a proper BAA chain exists.** The scrubber enforces the boundary in
code: a patient reference that is not a synthetic token (SYN-...) is a
scrub error, never accepted.

## What is in this slice

- Claim and payment state machines modeled as enums with explicit
  transition guards, never free-text statuses. A move the machine does not
  allow throws; it cannot be forced through the API.
- A deterministic claim scrubber: required fields, service-date window,
  charge ceiling, ICD-10 and CPT code shapes, and the synthetic-token rule.
  Every failure is reported per field; nothing is silently fixed.
- Claim lifecycle: Draft -> Scrubbed or NeedsCorrection -> Submitted ->
  Accepted or Denied -> Paid, with denied claims looping back to Draft for
  correction, and Void from Draft or NeedsCorrection.
- Every claim transition appends an audit row in the same unit of work.
- EF Core persistence (claims, audit, payments) over Postgres.
- A Blazor Server claims board and a small REST surface
  (GET /api/claims, POST /api/claims/{id}/transitions) with RFC 9457
  problem+json errors, for imports and integrations.

## Run it

Needs .NET 10 and Postgres.

```sh
export ConnectionStrings__ScrubLine="Host=localhost;Database=scrubline;Username=scrubline;Password=<password>"
dotnet run --project src/ScrubLine.Web
```

The checked-in appsettings connection string carries no password on
purpose. The slice creates its schema with EnsureCreated at startup;
production uses EF Core migrations, as the audit specifies.

## Tests

```sh
export SCRUBLINE_DB_PASSWORD=<password for the scrubline db user>
dotnet test
```

90 tests: the full claim transition matrix (every from/to pair follows the
machine), the payment machine, every scrub rule including the
synthetic-token refusal, and persistence round-trips of a claim with its
audit trail against a real Postgres test database (`scrubline_test`).

Deviations from the audit, recorded openly: the audit names Testcontainers
for tests; this build environment has no Docker, so a local Postgres 16
stands in, the same substitution as the other slices in this program. In
this sandbox the vstest testhost also fails to deploy its runtimeconfig,
so the suite was executed with the xUnit console runner (same tests, same
assertions, 90/90 pass); `dotnet test` works in a normal environment.
bUnit component tests and Playwright lifecycle tests are later slices.
