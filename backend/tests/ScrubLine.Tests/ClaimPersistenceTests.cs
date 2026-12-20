using Microsoft.EntityFrameworkCore;
using ScrubLine.Data;
using ScrubLine.Domain;

namespace ScrubLine.Tests;

/// <summary>
/// Persistence against a real Postgres test database (scrubline_test).
/// The audit names Testcontainers; this environment has no Docker, so a
/// local Postgres stands in, the same substitution as the other slices.
/// </summary>
public class ClaimPersistenceTests
{
    private static ScrubLineDbContext NewContext()
    {
        var password = Environment.GetEnvironmentVariable("SCRUBLINE_DB_PASSWORD")
                       ?? throw new InvalidOperationException("SCRUBLINE_DB_PASSWORD is not set");
        var connection = Environment.GetEnvironmentVariable("SCRUBLINE_TEST_DB_URL")
                         ?? $"Host=localhost;Database=scrubline_test;Username=scrubline;Password={password}";
        var options = new DbContextOptionsBuilder<ScrubLineDbContext>()
            .UseNpgsql(connection)
            .Options;
        return new ScrubLineDbContext(options);
    }

    [Fact]
    public async Task ClaimAndAuditSurviveARoundTrip()
    {
        await using (var setup = NewContext())
        {
            await setup.Database.EnsureDeletedAsync();
            await setup.Database.EnsureCreatedAsync();
        }

        Guid claimId;
        await using (var db = NewContext())
        {
            var claim = ClaimFixtures.ValidClaim();
            claim.ApplyScrub(ClaimScrubber.Scrub(claim, ClaimFixtures.Today), "biller");
            claim.TransitionTo(ClaimStatus.Submitted, "biller");
            claimId = claim.Id;
            db.Claims.Add(claim);
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
        {
            var loaded = await db.Claims.Include(c => c.Audit).SingleAsync(c => c.Id == claimId);
            Assert.Equal(ClaimStatus.Submitted, loaded.Status);
            Assert.Equal(3, loaded.Audit.Count); // create, scrub pass, submit
            Assert.Equal("SYN-0001", loaded.PatientRef);
        }
    }

    [Fact]
    public async Task PaymentRoundTrips()
    {
        await using (var setup = NewContext())
        {
            await setup.Database.EnsureCreatedAsync();
        }

        var payment = new Payment(Guid.NewGuid(), 175.50m);
        payment.TransitionTo(PaymentStatus.Applied);

        await using (var db = NewContext())
        {
            db.Payments.Add(payment);
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
        {
            var loaded = await db.Payments.SingleAsync(p => p.Id == payment.Id);
            Assert.Equal(PaymentStatus.Applied, loaded.Status);
            Assert.Equal(175.50m, loaded.Amount);
        }
    }
}
