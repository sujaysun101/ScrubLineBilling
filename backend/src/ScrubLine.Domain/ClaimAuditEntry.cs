namespace ScrubLine.Domain;

/// <summary>
/// One row per claim state change, appended by <see cref="Claim.TransitionTo"/>
/// in the same unit of work as the change itself. Append-only.
/// </summary>
public sealed class ClaimAuditEntry
{
    public long Id { get; set; }
    public Guid ClaimId { get; set; }
    public string Actor { get; set; } = "";
    public ClaimStatus? FromStatus { get; set; }
    public ClaimStatus ToStatus { get; set; }
    public DateTimeOffset At { get; set; }

    private ClaimAuditEntry()
    {
    }

    public ClaimAuditEntry(Guid claimId, string actor, ClaimStatus? from, ClaimStatus to)
    {
        ClaimId = claimId;
        Actor = actor;
        FromStatus = from;
        ToStatus = to;
        At = DateTimeOffset.UtcNow;
    }
}
