using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Mvc;

namespace BroxDistribution.Controllers
{
    /// <summary>Producer pages (/producers, /producers/{slug}) and region pages (/regions/{slug}).</summary>
    public class ProducersController : Controller
    {
        private readonly WineCatalogue _catalogue;
        private readonly ContentPages _pages;
        private readonly PageSeo _seo;

        public ProducersController(WineCatalogue catalogue, ContentPages pages, PageSeo seo)
        {
            _catalogue = catalogue;
            _pages = pages;
            _seo = seo;
        }

        [HttpGet("producers")]
        public async Task<IActionResult> Index()
        {
            this.SetSeo(PageSeo.Producers());
            return View(await _catalogue.ProducersAsync());
        }

        [HttpGet("producers/{slug}")]
        public async Task<IActionResult> Details(string slug)
        {
            var producer = await _catalogue.ProducerAsync(slug);
            if (producer is null)
            {
                return NotFound();
            }

            if (slug != producer.Slug)
            {
                return RedirectPermanent("/producers/" + producer.Slug);
            }

            this.SetSeo(_seo.Producer(producer));
            return View(producer);
        }

        [HttpGet("regions/{slug}")]
        public async Task<IActionResult> Region(string slug)
        {
            var region = await _catalogue.RegionAsync(slug);
            var hasOwnCopy = slug.Equals("tuscany", StringComparison.OrdinalIgnoreCase);

            // A region exists when we stock its wines; Tuscany also has a page of its own copy.
            if (region is null && !hasOwnCopy)
            {
                return NotFound();
            }

            var canonicalSlug = region?.Slug ?? "tuscany";
            if (slug != canonicalSlug)
            {
                return RedirectPermanent("/regions/" + canonicalSlug);
            }

            var copy = hasOwnCopy
                ? DefaultPageCopy.Tuscany
                : GenericRegionCopy(region!);
            var page = hasOwnCopy ? await _pages.GetAsync(copy) : new ResolvedPage(copy, copy.Heading, copy.Description, copy.Body, null);

            this.SetSeo(PageSeo.Region(region, copy with { Description = page.Description }, canonicalSlug));
            return View(new RegionViewModel(page, region));
        }

        private static PageCopy GenericRegionCopy(RegionSummary region) => new(
            "regions/" + region.Slug,
            "/regions/" + region.Slug,
            $"{region.Name} Wines | UK Trade Distributor | Brox",
            $"{region.Name} Wines for UK Trade",
            DefaultPageCopy.RegionIntro(region.Name),
            region.Name,
            DefaultPageCopy.RegionIntro(region.Name));
    }

    public sealed record RegionViewModel(ResolvedPage Page, RegionSummary? Region);
}
