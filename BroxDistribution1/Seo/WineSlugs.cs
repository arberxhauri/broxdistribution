using System.Text.RegularExpressions;
using BroxDistribution.Models;

namespace BroxDistribution.Seo
{
    /// <summary>
    /// Keeps each wine's URL slug in step with its name. A rename moves the old slug to
    /// PreviousSlugs, so links already shared or indexed still 301 to the new URL.
    /// </summary>
    public static partial class WineSlugs
    {
        /// <summary>
        /// Gives the wine a slug if it has none, or a new one if its name changed.
        /// Returns true when the slug changed (the caller should save the wine).
        /// </summary>
        public static bool Apply(Wine wine, IEnumerable<Wine> allWines)
        {
            ArgumentNullException.ThrowIfNull(wine);

            var desired = BaseSlug(wine);
            if (!string.IsNullOrEmpty(wine.Slug) && MatchesBase(wine.Slug, desired))
            {
                return false;
            }

            var others = allWines.Where(w => w.Id != wine.Id).ToList();
            var taken = new HashSet<string>(
                others.SelectMany(w => w.PreviousSlugs.Append(w.Slug ?? "")),
                StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(wine.Slug) && !wine.PreviousSlugs.Contains(wine.Slug, StringComparer.OrdinalIgnoreCase))
            {
                wine.PreviousSlugs = wine.PreviousSlugs.Append(wine.Slug).ToList();
            }

            wine.Slug = Unique(desired, taken);
            return true;
        }

        public static string BaseSlug(Wine wine)
        {
            var fromName = SeoText.Slug(wine.Name);
            return fromName.Length > 0 ? fromName : $"wine-{wine.Id}";
        }

        private static string Unique(string desired, HashSet<string> taken)
        {
            if (!taken.Contains(desired))
            {
                return desired;
            }

            for (var n = 2; ; n++)
            {
                var candidate = $"{desired}-{n}";
                if (!taken.Contains(candidate))
                {
                    return candidate;
                }
            }
        }

        // "barolo" and "barolo-2" both belong to a wine named "Barolo".
        private static bool MatchesBase(string slug, string desired) =>
            slug.Equals(desired, StringComparison.OrdinalIgnoreCase)
            || (slug.StartsWith(desired + "-", StringComparison.OrdinalIgnoreCase)
                && NumericSuffix().IsMatch(slug[(desired.Length + 1)..]));

        [GeneratedRegex(@"^\d+$")]
        private static partial Regex NumericSuffix();
    }
}
