namespace BroxDistribution.Helpers
{
    /// <summary>
    /// Maps a wine category (as entered in the admin, e.g. "Red Wine") to the CSS class
    /// that colours its swatch and tasting-note accent on the public site.
    /// </summary>
    public static class WineTone
    {
        private const string DefaultTone = "tone-other";

        private static readonly (string Keyword, string CssClass)[] Tones =
        {
            ("sparkling", "tone-sparkling"),
            ("champagne", "tone-sparkling"),
            ("prosecco", "tone-sparkling"),
            ("dessert", "tone-dessert"),
            ("sweet", "tone-dessert"),
            ("rosé", "tone-rose"),
            ("rose", "tone-rose"),
            ("white", "tone-white"),
            ("red", "tone-red"),
        };

        public static string CssClassFor(string? category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return DefaultTone;
            }

            foreach (var (keyword, cssClass) in Tones)
            {
                if (category.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    return cssClass;
                }
            }

            return DefaultTone;
        }
    }
}
