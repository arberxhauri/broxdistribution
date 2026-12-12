using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BroxDistribution.Seo
{
    /// <summary>Text rules for titles, descriptions, display names and URL slugs.</summary>
    public static partial class SeoText
    {
        public const int MaxTitleLength = 60;
        public const int MaxDescriptionLength = 155;

        // Appellations and numerals stay in capitals: "Chianti Classico DOCG", "Riserva II".
        private static readonly HashSet<string> KeepUpper = new(StringComparer.OrdinalIgnoreCase)
        {
            "DOC", "DOCG", "IGT", "IGP", "DOP", "AOC", "AOP", "VDP", "DO", "DOCa", "UK", "II", "III", "IV",
        };

        // Short joining words stay lower case unless they start the name.
        private static readonly HashSet<string> KeepLower = new(StringComparer.OrdinalIgnoreCase)
        {
            "di", "del", "della", "delle", "dei", "degli", "da", "de", "des", "du", "la", "le", "of", "and", "e", "d'",
        };

        /// <summary>
        /// The first candidate that fits in 60 characters; otherwise the last candidate cut at a word.
        /// Pass the fullest version first, e.g. "Name – Producer | Wholesale UK | Brox", then shorter ones.
        /// </summary>
        public static string Title(params string[] candidates)
        {
            if (candidates.Length == 0)
            {
                throw new ArgumentException("At least one title is required.", nameof(candidates));
            }

            var cleaned = candidates.Select(Squash).Where(c => c.Length > 0).ToList();
            return cleaned.FirstOrDefault(c => c.Length <= MaxTitleLength)
                ?? CutAtWord(cleaned.Last(), MaxTitleLength);
        }

        /// <summary>Squashes whitespace and cuts to 155 characters at a word boundary.</summary>
        public static string Description(string text) => CutAtWord(Squash(text), MaxDescriptionLength);

        /// <summary>"CHIANTI CLASSICO DOCG" → "Chianti Classico DOCG". Mixed-case input is left as typed.</summary>
        public static string TitleCase(string? name)
        {
            var squashed = Squash(name);
            if (squashed.Length == 0)
            {
                return squashed;
            }

            var isShouting = squashed.Any(char.IsLetter) && !squashed.Any(char.IsLower);
            var isQuiet = !squashed.Any(char.IsUpper);
            if (!isShouting && !isQuiet)
            {
                return squashed;
            }

            var words = squashed.Split(' ');
            var result = words.Select((word, index) => CaseWord(word, isFirst: index == 0));
            return string.Join(' ', result);
        }

        /// <summary>"Côtes de Provence Rosé" → "cotes-de-provence-rose".</summary>
        public static string Slug(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return "";
            }

            var withoutAccents = new StringBuilder();
            foreach (var c in text.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    withoutAccents.Append(c);
                }
            }

            var lower = withoutAccents.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
            return NonSlugChars().Replace(lower, "-").Trim('-');
        }

        private static string CaseWord(string word, bool isFirst)
        {
            if (KeepUpper.Contains(word))
            {
                return KeepUpper.First(k => k.Equals(word, StringComparison.OrdinalIgnoreCase));
            }

            if (!isFirst && KeepLower.Contains(word))
            {
                return word.ToLowerInvariant();
            }

            var lower = word.ToLowerInvariant();

            // Elided article: "d'asti" → "d'Asti".
            if (!isFirst && lower.Length > 2 && lower.StartsWith("d'", StringComparison.Ordinal))
            {
                return "d'" + CaseWord(lower[2..], isFirst: true);
            }

            // Hyphenated words: "saint-émilion" → "Saint-Émilion".
            var chars = lower.ToCharArray();
            var capitaliseNext = true;
            for (var i = 0; i < chars.Length; i++)
            {
                if (capitaliseNext && char.IsLetter(chars[i]))
                {
                    chars[i] = char.ToUpperInvariant(chars[i]);
                    capitaliseNext = false;
                }

                if (chars[i] is '-' or '\'')
                {
                    capitaliseNext = true;
                }
            }

            return new string(chars);
        }

        private static string Squash(string? text) =>
            string.IsNullOrWhiteSpace(text) ? "" : Whitespace().Replace(text.Trim(), " ");

        private static string CutAtWord(string text, int max)
        {
            if (text.Length <= max)
            {
                return text;
            }

            var cut = text[..max];
            var lastSpace = cut.LastIndexOf(' ');
            var trimmed = lastSpace > max / 2 ? cut[..lastSpace] : cut;
            return trimmed.TrimEnd(' ', ',', ';', ':', '–', '-', '|', '.');
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex Whitespace();

        [GeneratedRegex(@"[^a-z0-9]+")]
        private static partial Regex NonSlugChars();
    }
}
