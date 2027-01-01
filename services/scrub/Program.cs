using System;
using System.Collections.Generic;

namespace Sieve.Scrub;

public record ClaimLine(string ClaimId, string PatientKey, string CptCode, DateOnly ServiceDate, DateOnly FiledDate, int TimelyFilingDays, decimal AmountUsd);

public static class ClaimScrubber
{
    public static (List<string> DuplicateIds, List<string> LateIds) Scrub(IEnumerable<ClaimLine> claims)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var duplicates = new List<string>();
        var late = new List<string>();

        foreach (var c in claims)
        {
            var key = $"{c.PatientKey}|{c.CptCode}|{c.ServiceDate:yyyy-MM-dd}";
            if (!seen.Add(key))
            {
                duplicates.Add(c.ClaimId);
            }
            var daysElapsed = c.FiledDate.DayNumber - c.ServiceDate.DayNumber;
            if (daysElapsed > c.TimelyFilingDays)
            {
                late.Add(c.ClaimId);
            }
        }
        return (duplicates, late);
    }
}

public static class Program
{
    private static void Assert(bool ok, string msg)
    {
        if (!ok) throw new InvalidOperationException("FAIL: " + msg);
    }

    public static void Main()
    {
        var sample = new[]
        {
            new ClaimLine("CLM-1", "SYN-001", "99213", new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 20), 90, 125.00m),
            new ClaimLine("CLM-2", "SYN-001", "99213", new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 25), 90, 125.00m),
            new ClaimLine("CLM-3", "SYN-002", "93000", new DateOnly(2026, 6, 1), new DateOnly(2026, 11, 15), 90, 210.00m),
        };
        var (dups, late) = ClaimScrubber.Scrub(sample);
        Assert(dups.Count == 1 && dups[0] == "CLM-2", $"Expected duplicate [CLM-2], got [{string.Join(",", dups)}]");
        Assert(late.Count == 1 && late[0] == "CLM-3", $"Expected late [CLM-3], got [{string.Join(",", late)}]");
        Console.WriteLine("Sieve.Scrub tests: ALL PASSED (synthetic data only)");
    }
}
