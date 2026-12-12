using BroxDistribution.Models;
using BroxDistribution.Repositories;
using BroxDistribution.Seo;
using BroxDistribution.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BroxDistribution.Controllers
{
    /// <summary>Admin editing for producer details, the editable pages and trade guides.</summary>
    [Authorize(Roles = "Admin")]
    [Route("admin/content")]
    public class AdminContentController : Controller
    {
        private readonly ProducerRepository _producers;
        private readonly PageContentRepository _pages;
        private readonly GuideRepository _guides;
        private readonly WineCatalogue _catalogue;
        private readonly ContentPages _contentPages;

        public AdminContentController(
            ProducerRepository producers,
            PageContentRepository pages,
            GuideRepository guides,
            WineCatalogue catalogue,
            ContentPages contentPages)
        {
            _producers = producers;
            _pages = pages;
            _guides = guides;
            _catalogue = catalogue;
            _contentPages = contentPages;
        }

        // ---------------- Producers ----------------

        [HttpGet("producers")]
        public async Task<IActionResult> Producers() => View(await _catalogue.ProducersAsync());

        [HttpGet("producers/{slug}")]
        public async Task<IActionResult> EditProducer(string slug)
        {
            var summary = await _catalogue.ProducerAsync(slug);
            if (summary is null) return NotFound();

            var record = await _producers.GetBySlugAsync(summary.Slug) ?? new Producer
            {
                Name = summary.Name,
                Slug = summary.Slug,
                Region = summary.Region,
            };
            return View(record);
        }

        [HttpPost("producers/{slug}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProducer(string slug, Producer form)
        {
            var summary = await _catalogue.ProducerAsync(slug);
            if (summary is null) return NotFound();
            if (!ModelState.IsValid) return View(form);

            var existing = await _producers.GetBySlugAsync(summary.Slug);
            var record = existing ?? new Producer();
            record.Name = form.Name.Trim();
            record.Slug = summary.Slug; // matched to the wines' Brand, not editable
            record.Region = Clean(form.Region);
            record.Description = Clean(form.Description);
            record.Website = Clean(form.Website);
            record.LogoUrl = Clean(form.LogoUrl);
            record.UpdatedAt = DateTime.UtcNow;

            if (existing is null) await _producers.AddAsync(record);
            else await _producers.UpdateAsync(record);

            TempData["Success"] = $"{record.Name} saved.";
            return RedirectToAction(nameof(Producers));
        }

        // ---------------- Pages ----------------

        [HttpGet("pages")]
        public async Task<IActionResult> Pages()
        {
            var resolved = new List<ResolvedPage>();
            foreach (var copy in ContentPages.All)
            {
                resolved.Add(await _contentPages.GetAsync(copy));
            }

            return View(resolved);
        }

        [HttpGet("pages/edit")]
        public async Task<IActionResult> EditPage(string key)
        {
            var copy = ContentPages.Find(key);
            if (copy is null) return NotFound();

            var stored = await _pages.GetByKeyAsync(copy.Key);
            ViewData["Copy"] = copy;
            return View(stored ?? new PageContent { Key = copy.Key, Body = copy.Body });
        }

        [HttpPost("pages/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPage(PageContent form)
        {
            var copy = ContentPages.Find(form.Key);
            if (copy is null) return NotFound();
            if (!ModelState.IsValid)
            {
                ViewData["Copy"] = copy;
                return View(form);
            }

            var existing = await _pages.GetByKeyAsync(copy.Key);
            var record = existing ?? new PageContent { Key = copy.Key };
            record.Heading = Clean(form.Heading);
            record.MetaDescription = Clean(form.MetaDescription);
            record.Body = form.Body.Trim();
            record.UpdatedAt = DateTime.UtcNow;

            if (existing is null) await _pages.AddAsync(record);
            else await _pages.UpdateAsync(record);

            TempData["Success"] = $"{copy.BreadcrumbName} page saved.";
            return RedirectToAction(nameof(Pages));
        }

        // ---------------- Guides ----------------

        [HttpGet("guides")]
        public async Task<IActionResult> Guides()
        {
            var guides = await _guides.GetAllAsync();
            return View(guides.OrderByDescending(g => g.UpdatedAt ?? DateTime.MinValue).ToList());
        }

        [HttpGet("guides/new")]
        public async Task<IActionResult> CreateGuide()
        {
            await LoadWineChoicesAsync();
            return View("EditGuide", new Guide());
        }

        [HttpGet("guides/{id:int}")]
        public async Task<IActionResult> EditGuide(int id)
        {
            var guide = await _guides.GetByIdAsync(id);
            if (guide is null) return NotFound();

            await LoadWineChoicesAsync();
            return View(guide);
        }

        [HttpPost("guides/save")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveGuide(Guide form)
        {
            if (!ModelState.IsValid)
            {
                await LoadWineChoicesAsync();
                return View("EditGuide", form);
            }

            var all = (await _guides.GetAllAsync()).ToList();
            var existing = form.Id > 0 ? all.FirstOrDefault(g => g.Id == form.Id) : null;
            if (form.Id > 0 && existing is null) return NotFound();

            var guide = existing ?? new Guide();
            guide.Title = form.Title.Trim();
            guide.Summary = form.Summary.Trim();
            guide.Body = form.Body.Trim();
            guide.RelatedWineIds = form.RelatedWineIds.Distinct().ToList();
            guide.Slug = UniqueGuideSlug(Clean(form.Slug) ?? guide.Title, guide.Id, all);
            guide.UpdatedAt = DateTime.UtcNow;
            if (form.IsPublished && !guide.IsPublished)
            {
                guide.PublishedAt ??= DateTime.UtcNow;
            }

            guide.IsPublished = form.IsPublished;

            if (existing is null) await _guides.AddAsync(guide);
            else await _guides.UpdateAsync(guide);

            TempData["Success"] = $"Guide \"{guide.Title}\" saved.";
            return RedirectToAction(nameof(Guides));
        }

        [HttpPost("guides/{id:int}/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteGuide(int id)
        {
            var guide = await _guides.GetByIdAsync(id);
            if (guide is not null)
            {
                await _guides.DeleteAsync(id);
                TempData["Success"] = $"Guide \"{guide.Title}\" deleted.";
            }

            return RedirectToAction(nameof(Guides));
        }

        private async Task LoadWineChoicesAsync()
        {
            var wines = await _catalogue.ActiveAsync();
            ViewData["Wines"] = wines.OrderBy(WineDisplay.NameWithProducer).ToList();
        }

        private static string UniqueGuideSlug(string text, int id, IReadOnlyList<Guide> all)
        {
            var baseSlug = SeoText.Slug(text);
            if (baseSlug.Length == 0) baseSlug = "guide";

            var slug = baseSlug;
            for (var n = 2; all.Any(g => g.Id != id && string.Equals(g.Slug, slug, StringComparison.OrdinalIgnoreCase)); n++)
            {
                slug = $"{baseSlug}-{n}";
            }

            return slug;
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
