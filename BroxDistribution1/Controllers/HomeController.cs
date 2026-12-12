// Controllers/HomeController.cs
using BroxDistribution.Models;
using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BroxDistribution.Controllers
{
    public class HomeController : Controller
    {
        // How many wines the home page shows under "Featured wines".
        private const int FeaturedWineCount = 4;

        private readonly WineCatalogue _catalogue;
        private readonly ILogger<HomeController> _logger;

        public HomeController(WineCatalogue catalogue, ILogger<HomeController> logger)
        {
            _catalogue = catalogue;
            _logger = logger;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            this.SetSeo(PageSeo.Home());
            return View(await LoadHomeAsync());
        }

        /// <summary>
        /// Featured wines and producers for the home page. Both sections are optional, so a failure
        /// to read the catalogue hides them rather than breaking the page.
        /// </summary>
        private async Task<HomeViewModel> LoadHomeAsync()
        {
            try
            {
                var wines = await _catalogue.ActiveAsync();
                var producers = await _catalogue.ProducersAsync();
                return new HomeViewModel(
                    wines.OrderByDescending(w => w.Id).Take(FeaturedWineCount).ToList(),
                    producers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not load the catalogue for the home page");
                return new HomeViewModel(Array.Empty<Wine>(), Array.Empty<ProducerSummary>());
            }
        }

        [HttpGet("privacy")]
        public IActionResult Privacy()
        {
            this.SetSeo(PageSeo.Privacy());
            return View();
        }

        // ---- Old URLs: one permanent redirect each, query string kept. ----

        [HttpGet("home"), HttpGet("home/index")]
        public IActionResult LegacyHome() => RedirectPermanent("/");

        [HttpGet("home/privacy")]
        public IActionResult LegacyPrivacy() => RedirectPermanent("/privacy");

        [HttpGet("home/contact")]
        public IActionResult LegacyContact() => RedirectPermanent("/contact" + Request.QueryString);

        [HttpGet("home/contactsuccess")]
        public IActionResult LegacyContactSuccess() => RedirectPermanent("/contact/thank-you");

        // ---- Errors ----

        [Route("error")]
        public IActionResult Error()
        {
            var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (feature?.Error is { } error)
            {
                _logger.LogError(error, "Unhandled exception on {Path}", feature.Path);
            }

            Response.StatusCode = StatusCodes.Status500InternalServerError;
            this.SetSeo(PageSeo.Error());
            return View("Error");
        }

        [Route("error/{code:int}")]
        public IActionResult StatusCodePage(int code)
        {
            Response.StatusCode = code;
            if (code != StatusCodes.Status404NotFound)
            {
                this.SetSeo(PageSeo.Error());
                return View("Error");
            }

            var original = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            this.SetSeo(PageSeo.NotFound(original?.OriginalPath ?? "/"));
            return View("NotFound");
        }
    }

    public sealed record HomeViewModel(IReadOnlyList<Wine> FeaturedWines, IReadOnlyList<ProducerSummary> Producers);
}
