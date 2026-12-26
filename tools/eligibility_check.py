"""Claim eligibility pre-check rules (administrative only, no medical advice)."""
from dataclasses import dataclass, field

@dataclass
class Claim:
    patient_id: str
    payer: str
    procedure_code: str
    has_authorization: bool = False
    coverage_active: bool = False
    deductible_met: bool = False
    requires_authorization: bool = False
    missing_fields: list = field(default_factory=list)

def check_eligibility(claim):
    reasons = []
    if not claim.patient_id:
        reasons.append("missing patient_id")
    if not claim.payer:
        reasons.append("missing payer")
    if not claim.procedure_code:
        reasons.append("missing procedure_code")
    if claim.missing_fields:
        reasons.append("missing fields: " + ", ".join(sorted(claim.missing_fields)))
    if not claim.coverage_active:
        reasons.append("coverage inactive")
    if claim.requires_authorization and not claim.has_authorization:
        reasons.append("prior authorization required")
    return (not reasons, reasons)

def patient_responsibility_note(claim):
    if not claim.deductible_met:
        return "deductible not met: patient may owe up to the deductible amount"
    return "deductible met"

def batch_check(claims):
    results = {}
    for c in claims:
        ok, reasons = check_eligibility(c)
        results[c.patient_id or "<unknown>"] = {"eligible": ok, "reasons": reasons}
    return results
