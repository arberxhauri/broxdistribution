namespace BroxDistribution1.Models;

/// <summary>
/// Cloudflare Turnstile keys. Leave empty to disable the check - the rest of the
/// spam protection carries on working either way.
/// </summary>
public class TurnstileSettings
{
    public string SiteKey { get; set; } = "";

    public string SecretKey { get; set; } = "";
}
