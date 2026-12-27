import unittest

from tools.ar_guard import audit_claims_ar


class TestArGuard(unittest.TestCase):
    def test_flags_aging_deadlines_and_duplicates(self):
        claims = [
            {"claim_id": "CLM-1", "patient_id": "DEMO-1", "code": "99213", "payer": "Aetna", "service_date": "2026-09-01", "status": "unpaid"},
            {"claim_id": "CLM-2", "patient_id": "DEMO-1", "code": "99213", "payer": "Aetna", "service_date": "2026-09-01", "status": "unpaid"},
            {"claim_id": "CLM-3", "patient_id": "DEMO-2", "code": "99214", "payer": "Medicare", "service_date": "2026-11-15", "status": "unpaid"},
            {"claim_id": "CLM-4", "patient_id": "DEMO-3", "code": "99212", "payer": "Aetna", "service_date": "2026-08-01", "status": "paid"},
        ]
        res = audit_claims_ar(
            claims,
            as_of="2026-12-27",
            payer_filing_days={"aetna": 90, "medicare": 365},
        )
        self.assertEqual(res["unpaid_over_60_days"], ["CLM-1", "CLM-2"])
        self.assertEqual(res["filing_breaches"], ["CLM-1", "CLM-2"])
        self.assertEqual(len(res["duplicate_groups"]), 1)
        self.assertEqual(res["duplicate_groups"][0]["claim_ids"], ["CLM-1", "CLM-2"])
        self.assertEqual(res["claims"][0]["timely_filing_deadline"], "2026-11-30")
        self.assertEqual(res["claims"][2]["timely_filing_deadline"], "2027-11-15")

    def test_rejects_bad_dates_or_missing_ids(self):
        with self.assertRaises(ValueError):
            audit_claims_ar([{"claim_id": "", "patient_id": "DEMO-1", "code": "99213", "service_date": "2026-10-01"}], as_of="2026-12-27")
        with self.assertRaises(ValueError):
            audit_claims_ar([{"claim_id": "CLM-9", "patient_id": "DEMO-1", "code": "99213", "service_date": "not-a-date"}], as_of="2026-12-27")


if __name__ == "__main__":
    unittest.main()
