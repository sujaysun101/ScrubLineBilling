using System.Text.RegularExpressions;

namespace ScrubLine.Domain;

/// <summary>One scrub failure, tied to the field that failed (the per-row error report).</summary>
public sealed record ScrubError(string Field, string Code, string Message);

/// <summary>The outcome of scrubbing one claim: pass, or the full error list.</summary>
public sealed record ScrubResult(bool Passed, IReadOnlyList<ScrubError> Errors);

/// <summary>
/// Deterministic claim scrub rules. A claim that fails any rule goes to
/// NeedsCorrection with every failure reported, never a silent fix-up.
///
/// The first rule enforces this system's honesty boundary in code: patient
/// references must be synthetic tokens (SYN-...). Real patient identifiers
/// do not belong in this system.
/// </summary>
public static partial class ClaimScrubber
{
    public static ScrubResult Scrub(Claim claim, DateOnly today)
    {
        var errors = new List<ScrubError>();

        if (string.IsNullOrWhiteSpace(claim.PatientRef))
        {
            errors.Add(new ScrubError("PatientRef", "required", "Patient reference is required"));
        }
        else if (!claim.PatientRef.StartsWith("SYN-", StringComparison.Ordinal))
        {
            errors.Add(new ScrubError("PatientRef", "not_synthetic",
                "Patient reference must be a synthetic token (SYN-...); real identifiers are not accepted"));
        }

        if (string.IsNullOrWhiteSpace(claim.PayerName))
        {
            errors.Add(new ScrubError("PayerName", "required", "Payer name is required"));
        }

        if (claim.ServiceDate > today)
        {
            errors.Add(new ScrubError("ServiceDate", "in_future", "Service date cannot be in the future"));
        }
        else if (claim.ServiceDate < new DateOnly(2020, 1, 1))
        {
            errors.Add(new ScrubError("ServiceDate", "too_old", "Service date is before the supported window (2020-01-01)"));
        }

        if (claim.ChargeAmount <= 0)
        {
            errors.Add(new ScrubError("ChargeAmount", "not_positive", "Charge amount must be greater than zero"));
        }
        else if (claim.ChargeAmount > 1_000_000m)
        {
            errors.Add(new ScrubError("ChargeAmount", "too_large", "Charge amount exceeds the single-claim ceiling"));
        }

        if (string.IsNullOrWhiteSpace(claim.DiagnosisCode) || !Icd10().IsMatch(claim.DiagnosisCode))
        {
            errors.Add(new ScrubError("DiagnosisCode", "bad_format",
                "Diagnosis code must look like an ICD-10 code (e.g. M54.5)"));
        }

        if (string.IsNullOrWhiteSpace(claim.ProcedureCode) || !Cpt().IsMatch(claim.ProcedureCode))
        {
            errors.Add(new ScrubError("ProcedureCode", "bad_format",
                "Procedure code must be a 5-digit CPT style code"));
        }

        return new ScrubResult(errors.Count == 0, errors);
    }

    [GeneratedRegex(@"^[A-Z][0-9]{2}(\.[0-9A-Z]{1,4})?$")]
    private static partial Regex Icd10();

    [GeneratedRegex(@"^[0-9]{5}$")]
    private static partial Regex Cpt();
}
