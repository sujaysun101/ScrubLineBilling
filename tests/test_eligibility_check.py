import sys; sys.path.insert(0, "tools")
from eligibility_check import Claim, check_eligibility, patient_responsibility_note, batch_check

GOOD = Claim("P1", "Aetna", "99213", has_authorization=True, coverage_active=True,
             deductible_met=True, requires_authorization=True)

def test_eligible_claim():
    assert check_eligibility(GOOD) == (True, [])

def test_multiple_failures_collected():
    bad = Claim("", "", "", coverage_active=False, requires_authorization=True,
                missing_fields=["dob"])
    ok, reasons = check_eligibility(bad)
    assert ok is False
    assert "missing patient_id" in reasons
    assert "coverage inactive" in reasons
    assert "prior authorization required" in reasons
    assert "missing fields: dob" in reasons

def test_no_auth_needed_when_not_required():
    c = Claim("P2", "BCBS", "99213", coverage_active=True)
    assert check_eligibility(c)[0] is True

def test_responsibility_note_and_batch():
    assert patient_responsibility_note(GOOD) == "deductible met"
    assert "deductible not met" in patient_responsibility_note(
        Claim("P3", "X", "1", coverage_active=True))
    out = batch_check([GOOD])
    assert out["P1"]["eligible"] is True
