using System.Globalization;
using System.Text;
using System.Xml;
using BroxDistribution.Repositories;
using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace BroxDistribution.Controllers
{
    /// <summary>/sitemap.xml: every public page, absolute https URLs, lastmod where known.</summary>
    public class SitemapController : Controller
    {
        private const string SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";
        private const int CacheSeconds = 3600;

        private readonly WineCatalogue _catalogue;
        private readonly GuideRepository _guides;
        private readonly ContentPages _pages;
        private readonly ISiteUrls _urls;

        public SitemapController(WineCatalogue catalogue, GuideRepository guides, ContentPages pages, ISiteUrls urls)
        {
            _catalogue = catalogue;
            _guides = guides;
            _pages = pages;
            _urls = urls;
        }

        [HttpGet("sitemap.xml")]
        [OutputCache(Duration = CacheSeconds)]
        [ResponseCache(Duration = CacheSeconds, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> Index()
        {
            var entries = await CollectAsync();
            return Content(Write(entries), "application/xml", Encoding.UTF8);
        }

        private async Task<IReadOnlyList<(string Path, DateTime? LastModified)>> CollectAsync()
        {
            var wines = await _catalogue.ActiveAsync();
            var producers = await _catalogue.ProducersAsync();
            var regions = await _catalogue.RegionsAsync();
            var guides = await _guides.GetPublishedAsync();
            var newestWine = wines.Max(w => w.UpdatedAt);

            var entries = new List<(string, DateTime?)>
            {
                ("/", newestWine),
                ("/wines", newestWine),
                ("/producers", producers.Max(p => p.UpdatedAt)),
                ("/contact", null),
            };

            foreach (var copy in ContentPages.All)
            {
                var page = await _pages.GetAsync(copy);
                entries.Add((copy.Path, page.UpdatedAt));
            }

            entries.AddRange(wines.Select(w => (WineDisplay.Path(w), w.UpdatedAt)));
            entries.AddRange(producers.Select(p => ("/producers/" + p.Slug, p.UpdatedAt)));
            entries.AddRange(regions
                .Where(r => r.Slug != "tuscany") // already listed with the editable pages
                .Select(r => ("/regions/" + r.Slug, r.UpdatedAt)));

            if (guides.Count > 0)
            {
                entries.Add(("/guides", guides.Max(g => g.UpdatedAt ?? g.PublishedAt)));
                entries.AddRange(guides.Select(g => ("/guides/" + g.Slug, g.UpdatedAt ?? g.PublishedAt)));
            }

            return entries
                .DistinctBy(e => e.Item1, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private string Write(IEnumerable<(string Path, DateTime? LastModified)> entries)
        {
            var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
            using var stream = new MemoryStream();
            using (var xml = XmlWriter.Create(stream, settings))
            {
                xml.WriteStartDocument();
                xml.WriteStartElement("urlset", SitemapNamespace);
                foreach (var (path, lastModified) in entries)
                {
                    xml.WriteStartElement("url");
                    xml.WriteElementString("loc", _urls.Absolute(path));
                    if (lastModified is { } date)
                    {
                        xml.WriteElementString("lastmod", date.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    }

                    xml.WriteEndElement();
                }

                xml.WriteEndElement();
                xml.WriteEndDocument();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }
    }
}
