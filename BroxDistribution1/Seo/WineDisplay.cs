using BroxDistribution.Models;

namespace BroxDistribution.Seo
{
    /// <summary>How a wine is named, linked and pictured on the public site.</summary>
    public static class WineDisplay
    {
        // The admin used to store this path when no image was uploaded; nothing is served there.
        private const string LegacyPlaceholderImage = "/images/wines/default-wine.jpg";

        public static string Name(Wine wine) => SeoText.TitleCase(wine.Name);

        public static string Producer(Wine wine) => SeoText.TitleCase(wine.Brand);

        public static string ProducerSlug(Wine wine) => SeoText.Slug(wine.Brand);

        /// <summary>"Chianti Classico DOCG – Convino", or just the name when there is no producer.</summary>
        public static string NameWithProducer(Wine wine)
        {
            var producer = Producer(wine);
            return producer.Length > 0 ? $"{Name(wine)} – {producer}" : Name(wine);
        }

        public static string Path(Wine wine) => "/wines/" + wine.Slug;

        public static bool HasImage(Wine wine) =>
            !string.IsNullOrWhiteSpace(wine.ImageUrl)
            && !wine.ImageUrl.Equals(LegacyPlaceholderImage, StringComparison.OrdinalIgnoreCase);

        public static string AltText(Wine wine)
        {
            var producer = Producer(wine);
            return producer.Length > 0 ? $"Bottle of {producer} {Name(wine)}" : $"Bottle of {Name(wine)}";
        }
    }

    /// <summary>A wine card and the heading level its name takes on the page it appears in.</summary>
    public sealed record WineCard(Wine Wine, int HeadingLevel = 3);
}
