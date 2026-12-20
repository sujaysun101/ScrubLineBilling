namespace ScrubLine.Domain;

/// <summary>
/// A medical billing claim over synthetic or de-identified data only.
/// Patient references are synthetic tokens (SYN-...); this system does not
/// handle PHI and makes no HIPAA claims.
///
/// The status machine is explicit: <see cref="TransitionTo"/> refuses any
/// move that is not in <see cref="Allowed"/>, and every accepted move
/// appends a <see cref="ClaimAuditEntry"/>.
/// </summary>
public sealed class Claim
{
    private static readonly IReadOnlyDictionary<ClaimStatus, ClaimStatus[]> Allowed =
        new Dictionary<ClaimStatus, ClaimStatus[]>
        {
            // Scrub outcomes are applied through ApplyScrub, not TransitionTo,
            // but the moves themselves live here so the machine has one home.
            [ClaimStatus.Draft] = [ClaimStatus.Scrubbed, ClaimStatus.NeedsCorrection, ClaimStatus.Void],
            [ClaimStatus.NeedsCorrection] = [ClaimStatus.Draft, ClaimStatus.Void],
            [ClaimStatus.Scrubbed] = [ClaimStatus.Submitted],
            [ClaimStatus.Submitted] = [ClaimStatus.Accepted, ClaimStatus.Denied],
            [ClaimStatus.Denied] = [ClaimStatus.Draft], // corrected and resubmitted
            [ClaimStatus.Accepted] = [ClaimStatus.Paid],
            [ClaimStatus.Paid] = [],
            [ClaimStatus.Void] = []
        };

    private readonly List<ClaimAuditEntry> _audit = [];

    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Synthetic patient token, e.g. SYN-0001. Never a real identifier.</summary>
    public string PatientRef { get; private set; } = "";

    public string PayerName { get; private set; } = "";
    public DateOnly ServiceDate { get; private set; }
    public decimal ChargeAmount { get; private set; }

    /// <summary>ICD-10 style code, validated by the scrubber.</summary>
    public string DiagnosisCode { get; private set; } = "";

    /// <summary>CPT style 5-digit code, validated by the scrubber.</summary>
    public string ProcedureCode { get; private set; } = "";

    public ClaimStatus Status { get; private set; } = ClaimStatus.Draft;
    public IReadOnlyList<ClaimAuditEntry> Audit => _audit;

    private Claim()
    {
    }

    public Claim(string patientRef, string payerName, DateOnly serviceDate, decimal chargeAmount,
        string diagnosisCode, string procedureCode, string actor)
    {
        PatientRef = patientRef;
        PayerName = payerName;
        ServiceDate = serviceDate;
        ChargeAmount = chargeAmount;
        DiagnosisCode = diagnosisCode;
        ProcedureCode = procedureCode;
        _audit.Add(new ClaimAuditEntry(Id, actor, null, ClaimStatus.Draft));
    }

    public static bool CanTransition(ClaimStatus from, ClaimStatus to) =>
        Allowed.TryGetValue(from, out var next) && next.Contains(to);

    /// <summary>Move the claim, or throw <see cref="InvalidTransitionException"/>.</summary>
    public void TransitionTo(ClaimStatus next, string actor)
    {
        if (!CanTransition(Status, next))
        {
            throw new InvalidTransitionException(
                $"Claim in status {Status} cannot move to {next}");
        }
        var from = Status;
        Status = next;
        _audit.Add(new ClaimAuditEntry(Id, actor, from, next));
    }

    /// <summary>
    /// Apply a scrub result to a Draft claim: pass goes to Scrubbed, any error
    /// goes to NeedsCorrection with the error report kept on the result.
    /// </summary>
    public ScrubResult ApplyScrub(ScrubResult result, string actor)
    {
        TransitionTo(result.Passed ? ClaimStatus.Scrubbed : ClaimStatus.NeedsCorrection, actor);
        return result;
    }
}
