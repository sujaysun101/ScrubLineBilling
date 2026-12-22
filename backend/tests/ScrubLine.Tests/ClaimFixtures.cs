using ScrubLine.Domain;

namespace ScrubLine.Tests;

/// <summary>Shared claim fixtures and a state walker for the state machine tests.</summary>
public static class ClaimFixtures
{
    public static readonly DateOnly Today = new(2026, 12, 20);

    public static Claim ValidClaim(string actor = "biller") => new(
        patientRef: "SYN-0001",
        payerName: "Acme Health Plan",
        serviceDate: new DateOnly(2026, 6, 1),
        chargeAmount: 250.00m,
        diagnosisCode: "M54.5",
        procedureCode: "97110",
        actor: actor);

    /// <summary>Walk a fresh claim to the requested state using only legal moves.</summary>
    public static Claim InState(ClaimStatus target, string actor = "biller")
    {
        var claim = ValidClaim(actor);
        switch (target)
        {
            case ClaimStatus.Draft:
                break;
            case ClaimStatus.NeedsCorrection:
                claim.ApplyScrub(new ScrubResult(false,
                    [new ScrubError("ChargeAmount", "not_positive", "bad")]), actor);
                break;
            case ClaimStatus.Void:
                claim.TransitionTo(ClaimStatus.Void, actor);
                break;
            case ClaimStatus.Scrubbed:
                claim.ApplyScrub(ClaimScrubber.Scrub(claim, Today), actor);
                break;
            case ClaimStatus.Submitted:
                InStateScrubbed(claim, actor);
                claim.TransitionTo(ClaimStatus.Submitted, actor);
                break;
            case ClaimStatus.Accepted:
                InStateScrubbed(claim, actor);
                claim.TransitionTo(ClaimStatus.Submitted, actor);
                claim.TransitionTo(ClaimStatus.Accepted, actor);
                break;
            case ClaimStatus.Denied:
                InStateScrubbed(claim, actor);
                claim.TransitionTo(ClaimStatus.Submitted, actor);
                claim.TransitionTo(ClaimStatus.Denied, actor);
                break;
            case ClaimStatus.Paid:
                InStateScrubbed(claim, actor);
                claim.TransitionTo(ClaimStatus.Submitted, actor);
                claim.TransitionTo(ClaimStatus.Accepted, actor);
                claim.TransitionTo(ClaimStatus.Paid, actor);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(target));
        }
        return claim;
    }

    private static void InStateScrubbed(Claim claim, string actor) =>
        claim.ApplyScrub(ClaimScrubber.Scrub(claim, Today), actor);
}
