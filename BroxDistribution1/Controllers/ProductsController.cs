// Controllers/ProductsController.cs
using BroxDistribution.Models;
using BroxDistribution.Repositories;
using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Mvc;

namespace BroxDistribution.Controllers
{
    /// <summary>The wine list at /wines and each wine at /wines/{slug}. Views live in Views/Products.</summary>
    public class ProductsController : Controller
    {
        private readonly WineCatalogue _catalogue;
        private readonly WineRepository _wineRepository;
        private readonly PageSeo _seo;

        public ProductsController(WineCatalogue catalogue, WineRepository wineRepository, PageSeo seo)
        {
            _catalogue = catalogue;
            _wineRepository = wineRepository;
            _seo = seo;
        }

        [HttpGet("wines")]
        public async Task<IActionResult> Index(string? search)
        {
            var wines = await _catalogue.ActiveAsync();

            IEnumerable<Wine> shown = wines;
            if (!string.IsNullOrWhiteSpace(search))
            {
                shown = wines.Where(w => Matches(w, search));
            }

            // The canonical is always /wines, so search results never compete with the list.
            this.SetSeo(PageSeo.WineList());
            ViewData["Search"] = search;
            return View(shown.OrderBy(WineDisplay.Name).ToList());
        }

        [HttpGet("wines/{slug}")]
        public async Task<IActionResult> Details(string slug)
        {
            var lookup = await _catalogue.FindBySlugAsync(slug);
            if (lookup is null)
            {
                return NotFound();
            }

            if (!lookup.IsCurrentSlug || slug != lookup.Wine.Slug)
            {
                return RedirectPermanent(WineDisplay.Path(lookup.Wine));
            }

            var all = await _catalogue.ActiveAsync();
            this.SetSeo(_seo.Wine(lookup.Wine));
            return View(new WineDetailsViewModel(lookup.Wine, WineCatalogue.Related(lookup.Wine, all)));
        }

        // ---- Old URLs ----

        [HttpGet("products"), HttpGet("products/index")]
        public IActionResult LegacyIndex() => RedirectPermanent("/wines" + Request.QueryString);

        [HttpGet("products/details/{id:int}")]
        public async Task<IActionResult> LegacyDetails(int id)
        {
            var wine = await _wineRepository.GetByIdAsync(id);
            if (wine is null || wine.IsDeleted || string.IsNullOrWhiteSpace(wine.Slug))
            {
                return NotFound();
            }

            return RedirectPermanent(WineDisplay.Path(wine));
        }

        private static bool Matches(Wine wine, string search) =>
            new[] { wine.Name, wine.Brand, wine.Category, wine.Country, wine.Region, wine.Grape }
                .Any(field => (field ?? "").Contains(search, StringComparison.OrdinalIgnoreCase));
    }

    public sealed record WineDetailsViewModel(Wine Wine, IReadOnlyList<Wine> Related);
}
