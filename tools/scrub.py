"""Pre-submission claim checks on synthetic or de-identified data only. No PHI."""
import re
from datetime import date
def npi_valid(npi):
    s=str(npi)
    if not re.fullmatch(r"\d{10}",s): return False
    digits=[int(d) for d in "80840"+s]; total=0
    for i,d in enumerate(reversed(digits)):
        if i%2==1:
            d*=2
            if d>9: d-=9
        total+=d
    return total%10==0
def scrub(claim,today=None):
    today=today or date.today(); errors=[]
    if not npi_valid(claim.get("npi","")): errors.append("invalid NPI checksum")
    if not re.fullmatch(r"\d{5}",str(claim.get("cpt",""))): errors.append("CPT must be 5 digits")
    if not re.fullmatch(r"[A-Z]\d{2}(\.\d{1,4})?",str(claim.get("icd10",""))): errors.append("ICD-10 format invalid")
    dos=date.fromisoformat(claim["date_of_service"])
    if (today-dos).days>365: errors.append("timely filing risk: service over 365 days old")
    if float(claim.get("charge",0))<=0: errors.append("charge must be positive")
    return errors
