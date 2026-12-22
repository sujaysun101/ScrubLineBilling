namespace ScrubLine.Domain;

/// <summary>
/// Claim lifecycle. Modeled as an enum with explicit transition guards in
/// <see cref="Claim"/>; statuses are never free text.
/// </summary>
public enum ClaimStatus
{
    Draft,
    Scrubbed,
    NeedsCorrection,
    Submitted,
    Accepted,
    Denied,
    Paid,
    Void
}
