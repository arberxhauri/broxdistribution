using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Mvc;

namespace BroxDistribution.Controllers
{
    /// <summary>Admin-editable pages: /about and /services/{horeca|retail|logistics}.</summary>
    public class PagesController : Controller
    {
        private readonly ContentPages _pages;

        public PagesController(ContentPages pages)
        {
            _pages = pages;
        }

        [HttpGet("about")]
        public Task<IActionResult> About() => Render(DefaultPageCopy.About, isService: false);

        [HttpGet("services")]
        public IActionResult Services() => RedirectPermanent("/services/horeca");

        [HttpGet("services/{slug}")]
        public async Task<IActionResult> Service(string slug)
        {
            var key = slug.ToLowerInvariant();
            if (!DefaultPageCopy.Services.TryGetValue(key, out var copy))
            {
                return NotFound();
            }

            if (slug != key)
            {
                return RedirectPermanent(copy.Path);
            }

            return await Render(copy, isService: true);
        }

        private async Task<IActionResult> Render(PageCopy copy, bool isService)
        {
            var page = await _pages.GetAsync(copy);
            this.SetSeo(PageSeo.Page(copy, page.Description, isService));
            ViewData["IsService"] = isService;
            return View("Page", page);
        }
    }
}
