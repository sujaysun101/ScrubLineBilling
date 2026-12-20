using ScrubLine.Domain;

namespace ScrubLine.Tests;

/// <summary>
/// The audit (4.21) asks for full transition coverage on the billing state
/// machines: every allowed move succeeds, every other move is refused.
/// </summary>
public class ClaimStateMachineTests
{
    public static IEnumerable<object[]> AllPairs()
    {
        foreach (var from in Enum.GetValues<ClaimStatus>())
        {
            foreach (var to in Enum.GetValues<ClaimStatus>())
            {
                yield return [from, to];
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void EveryPairFollowsTheMachine(ClaimStatus from, ClaimStatus to)
    {
        var claim = ClaimFixtures.InState(from);
        if (Claim.CanTransition(from, to))
        {
            claim.TransitionTo(to, "tester");
            Assert.Equal(to, claim.Status);
        }
        else
        {
            Assert.Throws<InvalidTransitionException>(() => claim.TransitionTo(to, "tester"));
            Assert.Equal(from, claim.Status);
        }
    }

    [Fact]
    public void FullLifecycleWritesAnAuditRowPerMove()
    {
        var claim = ClaimFixtures.ValidClaim();
        claim.ApplyScrub(ClaimScrubber.Scrub(claim, ClaimFixtures.Today), "biller");
        claim.TransitionTo(ClaimStatus.Submitted, "biller");
        claim.TransitionTo(ClaimStatus.Accepted, "reviewer");
        claim.TransitionTo(ClaimStatus.Paid, "reviewer");

        Assert.Equal(ClaimStatus.Paid, claim.Status);
        Assert.Equal(
            new ClaimStatus?[] { null, ClaimStatus.Draft, ClaimStatus.Scrubbed, ClaimStatus.Submitted, ClaimStatus.Accepted },
            claim.Audit.Select(a => a.FromStatus).ToArray());
        Assert.Equal(
            new[] { ClaimStatus.Draft, ClaimStatus.Scrubbed, ClaimStatus.Submitted, ClaimStatus.Accepted, ClaimStatus.Paid },
            claim.Audit.Select(a => a.ToStatus).ToArray());
    }

    [Fact]
    public void DeniedClaimCanBeCorrectedAndResubmitted()
    {
        var claim = ClaimFixtures.InState(ClaimStatus.Denied);
        claim.TransitionTo(ClaimStatus.Draft, "biller");
        claim.ApplyScrub(ClaimScrubber.Scrub(claim, ClaimFixtures.Today), "biller");
        claim.TransitionTo(ClaimStatus.Submitted, "biller");
        Assert.Equal(ClaimStatus.Submitted, claim.Status);
    }

    [Fact]
    public void FailedScrubSendsClaimToNeedsCorrection()
    {
        var claim = new Claim("SYN-0002", "Acme Health Plan", new DateOnly(2026, 6, 1),
            0m, "M54.5", "97110", "biller");
        var result = claim.ApplyScrub(ClaimScrubber.Scrub(claim, ClaimFixtures.Today), "biller");
        Assert.False(result.Passed);
        Assert.Equal(ClaimStatus.NeedsCorrection, claim.Status);
    }
}
