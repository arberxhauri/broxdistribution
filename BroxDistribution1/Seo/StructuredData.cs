using System.Globalization;
using System.Text.Json;
using BroxDistribution.Models;

namespace BroxDistribution.Seo
{
    /// <summary>
    /// Builds schema.org JSON-LD as plain dictionaries. Empty values are left out entirely, so no
    /// null or blank field is ever emitted. Serialise with <see cref="Serialize"/>, which escapes
    /// &lt; and &gt; so the output is safe inside a &lt;script&gt; element.
    /// </summary>
    public static class StructuredData
    {
        public const string BusinessFragment = "/#business";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            // Default encoder: escapes <, >, & and quotes, so "</script>" can never appear in the output.
            WriteIndented = false,
        };

        public static string Serialize(object data) => JsonSerializer.Serialize(data, JsonOptions);

        public static IReadOnlyDictionary<string, object> Business(BusinessOptions business, ISiteUrls urls)
        {
            var address = Obj(
                ("@type", "PostalAddress"),
                ("streetAddress", business.StreetAddress),
                ("addressLocality", business.Locality),
                ("addressRegion", business.Region),
                ("postalCode", business.PostalCode),
                ("addressCountry", "GB"));

            var hours = new object[]
            {
                Obj(("@type", "OpeningHoursSpecification"),
                    ("dayOfWeek", new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" }),
                    ("opens", "09:00"), ("closes", "18:00")),
                Obj(("@type", "OpeningHoursSpecification"),
                    ("dayOfWeek", "Saturday"), ("opens", "10:00"), ("closes", "14:00")),
            };

            var sameAs = business.SameAs.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();

            return Obj(
                ("@context", "https://schema.org"),
                ("@type", "WholesaleStore"),
                ("@id", urls.Absolute(BusinessFragment)),
                ("name", business.Name),
                ("url", urls.Absolute("/")),
                ("logo", urls.Absolute("/lib/Images/logo.png")),
                ("image", urls.Absolute("/images/og-default.jpg")),
                ("description", "Italian wine distributor supplying restaurants, hotels and retailers across the UK."),
                ("telephone", business.Telephone),
                ("email", business.Email),
                ("address", address),
                ("areaServed", "GB"),
                ("openingHoursSpecification", hours),
                ("sameAs", sameAs));
        }

        public static IReadOnlyDictionary<string, object> Product(Wine wine, ISiteUrls urls, string imageUrl)
        {
            var properties = new List<object>();
            AddProperty(properties, "Grapes", wine.Grape);
            AddProperty(properties, "Region", Join(wine.Region, wine.Country));
            AddProperty(properties, "ABV", wine.AlcoholPercentage > 0
                ? wine.AlcoholPercentage.ToString("0.#", CultureInfo.InvariantCulture) + "%"
                : null);
            AddProperty(properties, "Vintage", wine.Year > 0 ? wine.Year.Value.ToString(CultureInfo.InvariantCulture) : null);
            AddProperty(properties, "Bottle size", wine.BottleSizeMl > 0 ? $"{wine.BottleSizeMl} ml" : null);
            AddProperty(properties, "Case size", wine.CaseSize > 0 ? $"{wine.CaseSize} bottles" : null);

            var producer = WineDisplay.Producer(wine);

            return Obj(
                ("@context", "https://schema.org"),
                ("@type", "Product"),
                ("name", WineDisplay.Name(wine)),
                ("url", urls.Absolute(WineDisplay.Path(wine))),
                ("brand", producer.Length > 0 ? Obj(("@type", "Brand"), ("name", producer)) : null),
                ("category", wine.Category),
                ("image", urls.Absolute(imageUrl)),
                ("description", wine.Description),
                ("countryOfOrigin", wine.Country),
                ("additionalProperty", properties),
                ("seller", Obj(("@id", urls.Absolute(BusinessFragment)))));
        }

        public static IReadOnlyDictionary<string, object> Breadcrumbs(IReadOnlyList<Breadcrumb> trail, ISiteUrls urls)
        {
            var items = trail
                .Prepend(new Breadcrumb("Home", "/"))
                .Select((crumb, index) => (object)Obj(
                    ("@type", "ListItem"),
                    ("position", index + 1),
                    ("name", crumb.Name),
                    ("item", urls.Absolute(crumb.Path))))
                .ToList();

            return Obj(
                ("@context", "https://schema.org"),
                ("@type", "BreadcrumbList"),
                ("itemListElement", items));
        }

        public static IReadOnlyDictionary<string, object> Article(Guide guide, ISiteUrls urls, string imageUrl)
        {
            return Obj(
                ("@context", "https://schema.org"),
                ("@type", "Article"),
                ("headline", guide.Title),
                ("description", guide.Summary),
                ("url", urls.Absolute("/guides/" + guide.Slug)),
                ("image", urls.Absolute(imageUrl)),
                ("datePublished", IsoDate(guide.PublishedAt)),
                ("dateModified", IsoDate(guide.UpdatedAt ?? guide.PublishedAt)),
                ("author", Obj(("@id", urls.Absolute(BusinessFragment)), ("@type", "Organization"), ("name", "Brox Distribution"))),
                ("publisher", Obj(("@id", urls.Absolute(BusinessFragment)))));
        }

        /// <summary>A JSON object without the entries whose value is null, blank or an empty list.</summary>
        public static IReadOnlyDictionary<string, object> Obj(params (string Key, object? Value)[] entries)
        {
            var result = new Dictionary<string, object>();
            foreach (var (key, value) in entries)
            {
                if (HasValue(value))
                {
                    result[key] = value!;
                }
            }

            return result;
        }

        private static bool HasValue(object? value) => value switch
        {
            null => false,
            string s => !string.IsNullOrWhiteSpace(s),
            System.Collections.ICollection c => c.Count > 0,
            _ => true,
        };

        private static void AddProperty(List<object> properties, string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                properties.Add(Obj(("@type", "PropertyValue"), ("name", name), ("value", value)));
            }
        }

        private static string? Join(params string?[] parts)
        {
            var present = parts.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
            return present.Length == 0 ? null : string.Join(", ", present);
        }

        private static string? IsoDate(DateTime? date) =>
            date?.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }
}
