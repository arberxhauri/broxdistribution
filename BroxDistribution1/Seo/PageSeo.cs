using BroxDistribution.Models;
using BroxDistribution.Services;

namespace BroxDistribution.Seo
{
    /// <summary>Titles, descriptions, canonicals, breadcrumbs and JSON-LD for each kind of page.</summary>
    public sealed class PageSeo
    {
        private const string Brand = "Brox";
        private const string BrandFull = "Brox Distribution";

        private static readonly Breadcrumb WinesCrumb = new("Wines", "/wines");
        private static readonly Breadcrumb ProducersCrumb = new("Producers", "/producers");
        private static readonly Breadcrumb ServicesCrumb = new("Services", "/services/horeca");
        private static readonly Breadcrumb GuidesCrumb = new("Guides", "/guides");

        private readonly ISiteUrls _urls;

        public PageSeo(ISiteUrls urls)
        {
            _urls = urls;
        }

        public static SeoModel Home() => new()
        {
            Title = "Italian Wine Distributor London | Brox Distribution",
            Description = "Trade wine supplier for restaurants, hotels and retailers across the UK. Tuscan and Italian wines, account management and fast London delivery.",
            CanonicalPath = "/",
        };

        public static SeoModel WineList() => new()
        {
            Title = "Italian Wines for Trade | Chianti, Pinot Grigio | Brox",
            Description = "Browse our trade portfolio of Tuscan and Italian wines: Chianti Classico, Chianti Riserva, Vermentino, Pinot Grigio and more. Request trade pricing.",
            CanonicalPath = "/wines",
            Breadcrumbs = new[] { WinesCrumb },
        };

        public SeoModel Wine(Wine wine)
        {
            var name = WineDisplay.Name(wine);
            var producer = WineDisplay.Producer(wine);
            var withProducer = WineDisplay.NameWithProducer(wine);
            var image = WineDisplay.HasImage(wine) ? wine.ImageUrl! : SiteDefaults.OgImage;

            return new SeoModel
            {
                Title = SeoText.Title(
                    $"{withProducer} | Wholesale UK | {Brand}",
                    $"{withProducer} | {Brand}",
                    $"{name} | {Brand}"),
                Description = WineDescription(wine, name, producer),
                CanonicalPath = WineDisplay.Path(wine),
                OgImage = _urls.Absolute(image),
                OgType = "product",
                Breadcrumbs = new[] { WinesCrumb, new Breadcrumb(name, WineDisplay.Path(wine)) },
                JsonLd = new object[] { StructuredData.Product(wine, _urls, image) },
            };
        }

        public static SeoModel Contact() => new()
        {
            Title = "Contact Brox Distribution | Trade Wine Enquiries London",
            Description = "Open a trade account or request pricing. Call +44 7899 313864 or email info@broxdistribution.co.uk. Mon–Fri 9:00–18:00.",
            CanonicalPath = "/contact",
            Breadcrumbs = new[] { new Breadcrumb("Contact", "/contact") },
        };

        public static SeoModel ThankYou() => new()
        {
            Title = "Thank You | Brox Distribution",
            Description = "Thank you for your enquiry. We will reply within one business day.",
            CanonicalPath = "/contact/thank-you",
            NoIndex = true,
            Breadcrumbs = new[] { new Breadcrumb("Contact", "/contact"), new Breadcrumb("Thank you", "/contact/thank-you") },
        };

        public static SeoModel Privacy() => new()
        {
            Title = "Privacy Policy | Brox Distribution",
            Description = "How Brox Distribution collects, uses and protects the personal information you share with us through this website.",
            CanonicalPath = "/privacy",
            Breadcrumbs = new[] { new Breadcrumb("Privacy", "/privacy") },
        };

        public static SeoModel NotFound(string path) => new()
        {
            Title = "Page Not Found | Brox Distribution",
            Description = "The page you were looking for could not be found.",
            CanonicalPath = path,
            NoIndex = true,
        };

        public static SeoModel Error() => new()
        {
            Title = "Something Went Wrong | Brox Distribution",
            Description = "An unexpected error occurred. Please try again.",
            CanonicalPath = "/error",
            NoIndex = true,
        };

        public static SeoModel Producers() => new()
        {
            Title = "Italian Wine Producers | UK Trade Distributor | Brox",
            Description = "The Italian wine producers we represent in the UK. Family estates from Tuscany and beyond, available to restaurants, hotels and retailers.",
            CanonicalPath = "/producers",
            Breadcrumbs = new[] { ProducersCrumb },
        };

        public SeoModel Producer(ProducerSummary producer)
        {
            var path = "/producers/" + producer.Slug;
            var where = producer.Region is { Length: > 0 } region ? $" – {region}" : "";
            var description = !string.IsNullOrWhiteSpace(producer.Description)
                ? MarkdownRenderer.PlainText(producer.Description)
                : $"{producer.Name}{(where.Length > 0 ? $" from {producer.Region}" : "")}: {producer.Wines.Count} wines available to UK restaurants, hotels and retailers through Brox Distribution.";

            return new SeoModel
            {
                Title = SeoText.Title(
                    $"{producer.Name}{where} | UK Distributor | {Brand}",
                    $"{producer.Name} | UK Distributor | {Brand}",
                    $"{producer.Name} | {Brand}"),
                Description = SeoText.Description(description),
                CanonicalPath = path,
                Breadcrumbs = new[] { ProducersCrumb, new Breadcrumb(producer.Name, path) },
                JsonLd = new object[]
                {
                    StructuredData.Obj(
                        ("@context", "https://schema.org"),
                        ("@type", "Brand"),
                        ("name", producer.Name),
                        ("url", _urls.Absolute(path)),
                        ("logo", producer.LogoUrl is { Length: > 0 } logo ? _urls.Absolute(logo) : null),
                        ("sameAs", producer.Website)),
                },
            };
        }

        public static SeoModel Region(RegionSummary? region, PageCopy copy, string slug)
        {
            var path = "/regions/" + slug;
            var name = region?.Name ?? copy.BreadcrumbName;
            return new SeoModel
            {
                Title = SeoText.Title(copy.Title),
                Description = SeoText.Description(copy.Description),
                CanonicalPath = path,
                Breadcrumbs = new[] { WinesCrumb, new Breadcrumb(name, path) },
            };
        }

        public static SeoModel Page(PageCopy copy, string description, bool isService) => new()
        {
            Title = SeoText.Title(copy.Title),
            Description = SeoText.Description(description),
            CanonicalPath = copy.Path,
            Breadcrumbs = isService
                ? new[] { ServicesCrumb, new Breadcrumb(copy.BreadcrumbName, copy.Path) }
                : new[] { new Breadcrumb(copy.BreadcrumbName, copy.Path) },
        };

        public static SeoModel Guides() => new()
        {
            Title = "Italian Wine Guides for UK Trade | Brox Distribution",
            Description = "Practical guides to Italian wine for restaurants, hotels and retailers: regions, grapes, food pairing and building a wine list.",
            CanonicalPath = "/guides",
            Breadcrumbs = new[] { GuidesCrumb },
        };

        public SeoModel Guide(Guide guide)
        {
            var path = "/guides/" + guide.Slug;
            return new SeoModel
            {
                Title = SeoText.Title($"{guide.Title} | {BrandFull}", $"{guide.Title} | {Brand}", guide.Title),
                Description = SeoText.Description(string.IsNullOrWhiteSpace(guide.Summary) ? MarkdownRenderer.PlainText(guide.Body) : guide.Summary),
                CanonicalPath = path,
                OgType = "article",
                Breadcrumbs = new[] { GuidesCrumb, new Breadcrumb(guide.Title, path) },
                JsonLd = new object[] { StructuredData.Article(guide, _urls, SiteDefaults.OgImage) },
            };
        }

        private static string WineDescription(Wine wine, string name, string producer)
        {
            var by = producer.Length > 0 ? $" by {producer}" : "";
            var region = SeoText.TitleCase(!string.IsNullOrWhiteSpace(wine.Region) ? wine.Region : wine.Country);
            var grapes = wine.Grape?.Trim();
            var origin = (grapes, region) switch
            {
                ({ Length: > 0 }, { Length: > 0 }) => $", {grapes} from {region}",
                ({ Length: > 0 }, _) => $", {grapes}",
                (_, { Length: > 0 }) => $", from {region}",
                _ => "",
            };

            var full = $"{name}{by}{origin}. Tasting notes, serving tips and trade pricing for UK restaurants and retailers.";
            var shorter = $"{name}{by}{origin}. Tasting notes and trade pricing for UK restaurants and retailers.";
            var shortest = $"{name}{by}{origin}. Trade pricing for UK restaurants and retailers.";

            return new[] { full, shorter, shortest }.FirstOrDefault(d => d.Length <= SeoText.MaxDescriptionLength)
                ?? SeoText.Description(shortest);
        }
    }

    public static class SiteDefaults
    {
        public const string OgImage = "/images/og-default.jpg";
        public const int OgImageWidth = 1200;
        public const int OgImageHeight = 630;
    }
}
