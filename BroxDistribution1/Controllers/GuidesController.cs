using BroxDistribution.Repositories;
using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Mvc;

namespace BroxDistribution.Controllers
{
    /// <summary>Published trade guides at /guides and /guides/{slug}.</summary>
    public class GuidesController : Controller
    {
        private readonly GuideRepository _guides;
        private readonly WineCatalogue _catalogue;
        private readonly PageSeo _seo;

        public GuidesController(GuideRepository guides, WineCatalogue catalogue, PageSeo seo)
        {
            _guides = guides;
            _catalogue = catalogue;
            _seo = seo;
        }

        [HttpGet("guides")]
        public async Task<IActionResult> Index()
        {
            this.SetSeo(PageSeo.Guides());
            return View(await _guides.GetPublishedAsync());
        }

        [HttpGet("guides/{slug}")]
        public async Task<IActionResult> Details(string slug)
        {
            var guide = await _guides.GetPublishedBySlugAsync(slug);
            if (guide is null)
            {
                return NotFound();
            }

            if (slug != guide.Slug)
            {
                return RedirectPermanent("/guides/" + guide.Slug);
            }

            var wines = await _catalogue.ActiveAsync();
            var related = guide.RelatedWineIds
                .Select(id => wines.FirstOrDefault(w => w.Id == id))
                .OfType<Models.Wine>()
                .ToList();

            this.SetSeo(_seo.Guide(guide));
            return View(new GuideViewModel(guide, related));
        }
    }

    public sealed record GuideViewModel(Models.Guide Guide, IReadOnlyList<Models.Wine> RelatedWines);
}
