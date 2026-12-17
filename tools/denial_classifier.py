"""Classify claim denials by CARC into root cause, owner, and first fix."""
TAXONOMY={
 16:("missing_information","billing","Read the RARC, fix the named field, resubmit"),
 197:("authorization","front_office","Find the auth number or request retro review if payer allows"),
 50:("medical_necessity","coding","Check coverage policy/LCD against documentation, appeal if criteria met"),
 97:("bundling","coding","Review bundling edits and modifiers, correct or appeal"),
 11:("diagnosis_mismatch","coding","Verify diagnosis pointer and specificity, corrected claim"),
 4:("modifier_mismatch","coding","Fix the modifier and resubmit"),
 18:("duplicate","billing","Confirm original claim status before rebilling"),
 22:("coordination_of_benefits","eligibility","Verify primary payer, bill primary first, attach EOB"),
 27:("eligibility","eligibility","Re-verify coverage and member ID, rebill correct payer"),
 31:("eligibility","eligibility","Patient not identified; re-verify demographics and member ID"),
 29:("timely_filing","billing","Check filing limit and proof of timely submission, appeal with evidence"),
 96:("non_covered","front_office","Check benefit plan and any signed patient notice"),
}
GROUP={"CO":"provider_writeoff_or_fix","PR":"patient_responsibility","OA":"other_adjustment","PI":"payer_initiated"}
def classify(group_code, carc, rarc=None):
    root,owner,fix=TAXONOMY.get(int(carc),("unknown","billing","Manual review: unmapped CARC"))
    return {"group":group_code,"financial_routing":GROUP.get(group_code,"unknown"),
            "carc":int(carc),"rarc":rarc,"root_cause":root,"owner":owner,"first_fix":fix,
            "bill_patient":group_code=="PR"}
def summarize(denials):
    from collections import Counter
    causes=Counter(classify(d["group"],d["carc"])["root_cause"] for d in denials)
    owners=Counter(classify(d["group"],d["carc"])["owner"] for d in denials)
    return {"total":len(denials),"by_root_cause":dict(causes),"by_owner":dict(owners)}
