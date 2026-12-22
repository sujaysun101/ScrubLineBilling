using ScrubLine.Domain;

namespace ScrubLine.Tests;

public class ScrubberTests
{
    private static Claim ClaimWith(
        string patientRef = "SYN-0001",
        string payer = "Acme Health Plan",
        DateOnly? serviceDate = null,
        decimal amount = 250m,
        string icd = "M54.5",
        string cpt = "97110") => new(
            patientRef, payer, serviceDate ?? new DateOnly(2026, 6, 1), amount, icd, cpt, "biller");

    private static ScrubResult Scrub(Claim claim) => ClaimScrubber.Scrub(claim, ClaimFixtures.Today);

    [Fact]
    public void ValidSyntheticClaimPasses()
    {
        var result = Scrub(ClaimWith());
        Assert.True(result.Passed);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void RealLookingPatientRefIsRefused()
    {
        var result = Scrub(ClaimWith(patientRef: "123-45-6789"));
        Assert.False(result.Passed);
        Assert.Contains(result.Errors, e => e.Field == "PatientRef" && e.Code == "not_synthetic");
    }

    [Fact]
    public void FutureServiceDateFails()
    {
        var result = Scrub(ClaimWith(serviceDate: ClaimFixtures.Today.AddDays(1)));
        Assert.Contains(result.Errors, e => e.Field == "ServiceDate" && e.Code == "in_future");
    }

    [Fact]
    public void PreWindowServiceDateFails()
    {
        var result = Scrub(ClaimWith(serviceDate: new DateOnly(2019, 12, 31)));
        Assert.Contains(result.Errors, e => e.Field == "ServiceDate" && e.Code == "too_old");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void NonPositiveChargeFails(decimal amount)
    {
        var result = Scrub(ClaimWith(amount: amount));
        Assert.Contains(result.Errors, e => e.Field == "ChargeAmount" && e.Code == "not_positive");
    }

    [Fact]
    public void OversizedChargeFails()
    {
        var result = Scrub(ClaimWith(amount: 1_000_001m));
        Assert.Contains(result.Errors, e => e.Field == "ChargeAmount" && e.Code == "too_large");
    }

    [Theory]
    [InlineData("m54.5")]   // lowercase is not ICD-10 shape
    [InlineData("M5")]      // too short
    [InlineData("")]        // missing
    public void BadDiagnosisCodesFail(string icd)
    {
        var result = Scrub(ClaimWith(icd: icd));
        Assert.Contains(result.Errors, e => e.Field == "DiagnosisCode" && e.Code == "bad_format");
    }

    [Theory]
    [InlineData("9711")]    // 4 digits
    [InlineData("971100")]  // 6 digits
    [InlineData("ABCDE")]   // not digits
    public void BadProcedureCodesFail(string cpt)
    {
        var result = Scrub(ClaimWith(cpt: cpt));
        Assert.Contains(result.Errors, e => e.Field == "ProcedureCode" && e.Code == "bad_format");
    }

    [Fact]
    public void EveryFailureIsReportedNotJustTheFirst()
    {
        var result = Scrub(ClaimWith(patientRef: "", payer: "", amount: 0m, icd: "x", cpt: "y"));
        Assert.False(result.Passed);
        Assert.True(result.Errors.Count >= 5, $"expected at least 5 errors, got {result.Errors.Count}");
    }
}
