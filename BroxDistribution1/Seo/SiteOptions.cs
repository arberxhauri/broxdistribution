namespace BroxDistribution.Seo
{
    /// <summary>Public site address. Every canonical, og:url and sitemap URL is built from it.</summary>
    public sealed class SiteOptions
    {
        public const string SectionName = "Site";

        public string BaseUrl { get; init; } = "https://broxdistribution.co.uk";

        /// <summary>1200×630 share image for pages that have no picture of their own.</summary>
        public string DefaultOgImage { get; init; } = "/images/og-default.jpg";
    }

    /// <summary>
    /// The business's name, address and phone (NAP). Shown in the footer, the contact page and the
    /// structured data, so it must be identical everywhere. Empty values are simply not shown.
    /// </summary>
    public sealed class BusinessOptions
    {
        public const string SectionName = "Business";

        public string Name { get; init; } = "Brox Distribution";
        public string Telephone { get; init; } = "+447899313864";
        public string TelephoneDisplay { get; init; } = "+44 7899 313864";
        public string Email { get; init; } = "info@broxdistribution.co.uk";
        public string? StreetAddress { get; init; }
        public string? PostalCode { get; init; }
        public string Locality { get; init; } = "London";
        public string Region { get; init; } = "England";
        public string? CompaniesHouseNumber { get; init; }
        public string? AwrsUrn { get; init; }
        public string[] SameAs { get; init; } = Array.Empty<string>();
    }

    /// <summary>Analytics, loaded only when a provider and its id are configured.</summary>
    public sealed class AnalyticsOptions
    {
        public const string SectionName = "Analytics";

        /// <summary>"ga4", "plausible" or "umami"; anything else turns analytics off.</summary>
        public string? Provider { get; init; }

        /// <summary>GA4 measurement id (G-XXXX) or Umami website id.</summary>
        public string? SiteId { get; init; }

        /// <summary>Plausible's data-domain, usually broxdistribution.co.uk.</summary>
        public string? Domain { get; init; }

        /// <summary>Script URL for a self-hosted Plausible or Umami.</summary>
        public string? ScriptUrl { get; init; }

        public string? NormalisedProvider => Provider?.Trim().ToLowerInvariant();

        public bool IsEnabled => NormalisedProvider switch
        {
            "ga4" => !string.IsNullOrWhiteSpace(SiteId),
            "plausible" => !string.IsNullOrWhiteSpace(Domain),
            "umami" => !string.IsNullOrWhiteSpace(SiteId) && !string.IsNullOrWhiteSpace(ScriptUrl),
            _ => false,
        };
    }
}
