namespace BroxDistribution1.Models;

/// <summary>
/// One accepted contact form submission, kept only so the rate limits survive a
/// restart. Render spins the instance down when the site is idle, and without
/// this the counters would start from zero every time it wakes up.
/// Entries older than a day are pruned.
/// </summary>
public class SubmissionRecord
{
    public int Id { get; set; }

    public string Key { get; set; } = "";

    public DateTime At { get; set; }
}
