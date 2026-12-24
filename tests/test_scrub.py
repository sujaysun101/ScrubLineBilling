import unittest,sys; sys.path.insert(0,"tools")
from scrub import npi_valid,scrub
from datetime import date
class T(unittest.TestCase):
 def test_npi(self):
  self.assertTrue(npi_valid("1234567893")); self.assertFalse(npi_valid("1234567890"))
 def test_clean_claim(self):
  c={"npi":"1234567893","cpt":"99213","icd10":"J06.9","date_of_service":"2026-12-01","charge":150}
  self.assertEqual(scrub(c,date(2026,12,12)),[])
 def test_old_claim_flagged(self):
  c={"npi":"1234567893","cpt":"99213","icd10":"J06.9","date_of_service":"2024-01-01","charge":150}
  self.assertTrue(any("timely" in e for e in scrub(c,date(2026,12,12))))
if __name__=="__main__": unittest.main()
