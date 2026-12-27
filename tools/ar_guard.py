"""Aging A/R, timely-filing deadline, and duplicate-claim guard (synthetic demo data only)."""

from __future__ import annotations

from datetime import date, timedelta
from typing import Any, Mapping, Sequence


def _parse_iso_date(value: Any, field: str) -> date:
    if isinstance(value, date):
        return value
    text = str(value or "").strip()
    try:
        return date.fromisoformat(text)
    except ValueError as exc:
        raise ValueError(f"{field} must be an ISO date (YYYY-MM-DD)") from exc


def audit_claims_ar(
    claims: Sequence[Mapping[str, Any]],
    as_of: str | date,
    payer_filing_days: Mapping[str, int] | None = None,
    default_filing_days: int = 90,
    unpaid_alert_days: int = 60,
) -> dict[str, Any]:
    """Check unpaid claim aging, compute exact timely-filing deadline dates, and spot duplicates.

    Uses synthetic/demo identifiers only; do not supply real patient data (PHI).
    """
    today = _parse_iso_date(as_of, "as_of")
    rules = {str(k).strip().lower(): int(v) for k, v in (payer_filing_days or {}).items()}
    if default_filing_days <= 0:
        raise ValueError("default_filing_days must be greater than 0")
    if unpaid_alert_days < 0:
        raise ValueError("unpaid_alert_days must be non-negative")

    seen: dict[tuple[str, str, str], list[str]] = {}
    results: list[dict[str, Any]] = []
    unpaid_over_limit: list[str] = []
    filing_breaches: list[str] = []

    for claim in claims:
        claim_id = str(claim.get("claim_id", "")).strip()
        patient_id = str(claim.get("patient_id", "")).strip()
        code = str(claim.get("code", "")).strip().upper()
        payer = str(claim.get("payer", "")).strip()
        status = str(claim.get("status", "unpaid")).strip().lower()
        dos = _parse_iso_date(claim.get("service_date"), "service_date")

        if not claim_id or not patient_id or not code:
            raise ValueError("claim_id, patient_id, and code are required")

        filing_days = rules.get(payer.lower(), default_filing_days)
        if filing_days <= 0:
            raise ValueError(f"timely filing days for payer '{payer}' must be > 0")

        deadline = dos + timedelta(days=filing_days)
        age_days = (today - dos).days
        days_to_deadline = (deadline - today).days
        is_unpaid = status not in {"paid", "settled", "closed"}
        is_aging_alert = is_unpaid and age_days > unpaid_alert_days
        is_deadline_breached = is_unpaid and days_to_deadline < 0

        if is_aging_alert:
            unpaid_over_limit.append(claim_id)
        if is_deadline_breached:
            filing_breaches.append(claim_id)

        dup_key = (patient_id.lower(), dos.isoformat(), code)
        seen.setdefault(dup_key, []).append(claim_id)

        results.append(
            {
                "claim_id": claim_id,
                "payer": payer or "default",
                "service_date": dos.isoformat(),
                "age_days": age_days,
                "timely_filing_days": filing_days,
                "timely_filing_deadline": deadline.isoformat(),
                "days_to_deadline": days_to_deadline,
                "aging_alert": is_aging_alert,
                "deadline_breached": is_deadline_breached,
                "status": status,
            }
        )

    duplicates = [
        {"patient_id": k[0], "service_date": k[1], "code": k[2], "claim_ids": ids}
        for k, ids in seen.items()
        if len(ids) > 1
    ]

    return {
        "as_of": today.isoformat(),
        "total_claims": len(results),
        "unpaid_over_60_days": unpaid_over_limit,
        "filing_breaches": filing_breaches,
        "duplicate_groups": duplicates,
        "claims": results,
    }
