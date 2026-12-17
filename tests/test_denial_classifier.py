import sys,os; sys.path.insert(0,os.path.join(os.path.dirname(__file__),"..","tools"))
from denial_classifier import *
def test_known_carcs():
    assert classify("CO",197)["root_cause"]=="authorization"
    assert classify("CO",16,"N290")["owner"]=="billing"
    assert classify("CO",50)["root_cause"]=="medical_necessity"
def test_patient_responsibility_routing():
    r=classify("PR",1); assert r["bill_patient"] and r["financial_routing"]=="patient_responsibility"
    assert not classify("CO",97)["bill_patient"]
def test_unknown_carc_goes_to_manual_review():
    assert classify("CO",999)["root_cause"]=="unknown"
def test_summary():
    s=summarize([{"group":"CO","carc":16},{"group":"CO","carc":4},{"group":"CO","carc":197}])
    assert s["total"]==3 and s["by_owner"]["coding"]==1
