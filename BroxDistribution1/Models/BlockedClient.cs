namespace BroxDistribution1.Models;

/// <summary>
/// A client that tripped the spam limits often enough to earn a permanent block.
/// Key is either "ip:1.2.3.4", "mail:someone@example.com" or "dev:{guid}".
/// </summary>
public class BlockedClient
{
    public int Id { get; set; }

    public string Key { get; set; } = "";

    public string Reason { get; set; } = "";

    public DateTime BlockedAt { get; set; } = DateTime.UtcNow;
}
