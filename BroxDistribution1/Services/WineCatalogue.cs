using BroxDistribution.Helpers;
using BroxDistribution.Models;
using BroxDistribution.Repositories;
using BroxDistribution.Seo;
using SixLabors.ImageSharp;

namespace BroxDistribution.Services
{
    public sealed record WineLookup(Wine Wine, bool IsCurrentSlug);

    public sealed record ProducerSummary(
        string Name,
        string Slug,
        string? Region,
        string? Description,
        string? Website,
        string? LogoUrl,
        IReadOnlyList<Wine> Wines,
        DateTime? UpdatedAt);

    public sealed record RegionSummary(string Name, string Slug, IReadOnlyList<Wine> Wines, DateTime? UpdatedAt);

    /// <summary>
    /// Read model over the wine list: slug lookup, producers and regions derived from the wines,
    /// and related wines. Producers come from each wine's Brand; a Producer record only adds detail.
    /// </summary>
    public sealed class WineCatalogue
    {
        private const int RelatedWineCount = 3;

        private readonly WineRepository _wines;
        private readonly ProducerRepository _producers;
        private readonly IWebHostEnvironment _env;
        private readonly WineImageStore _images;
        private readonly ILogger<WineCatalogue> _logger;

        public WineCatalogue(
            WineRepository wines,
            ProducerRepository producers,
            IWebHostEnvironment env,
            WineImageStore images,
            ILogger<WineCatalogue> logger)
        {
            _images = images;
            _wines = wines;
            _producers = producers;
            _env = env;
            _logger = logger;
        }

        public async Task<IReadOnlyList<Wine>> ActiveAsync()
        {
            var wines = await _wines.GetActiveWinesAsync();
            return wines.Where(w => !string.IsNullOrWhiteSpace(w.Slug)).ToList();
        }

        public async Task<WineLookup?> FindBySlugAsync(string slug)
        {
            var wines = await ActiveAsync();
            var current = wines.FirstOrDefault(w => string.Equals(w.Slug, slug, StringComparison.OrdinalIgnoreCase));
            if (current is not null)
            {
                return new WineLookup(current, IsCurrentSlug: true);
            }

            var renamed = wines.FirstOrDefault(w => w.PreviousSlugs.Contains(slug, StringComparer.OrdinalIgnoreCase));
            return renamed is null ? null : new WineLookup(renamed, IsCurrentSlug: false);
        }

        public async Task<IReadOnlyList<ProducerSummary>> ProducersAsync()
        {
            var wines = await ActiveAsync();
            var records = (await _producers.GetAllAsync()).ToList();

            return wines
                .Where(w => WineDisplay.ProducerSlug(w).Length > 0)
                .GroupBy(WineDisplay.ProducerSlug, StringComparer.OrdinalIgnoreCase)
                .Select(group => ToProducer(group.Key, group.ToList(), records))
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public async Task<ProducerSummary?> ProducerAsync(string slug)
        {
            var producers = await ProducersAsync();
            return producers.FirstOrDefault(p => p.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<IReadOnlyList<RegionSummary>> RegionsAsync()
        {
            var wines = await ActiveAsync();
            return wines
                .Where(w => SeoText.Slug(w.Region).Length > 0)
                .GroupBy(w => SeoText.Slug(w.Region), StringComparer.OrdinalIgnoreCase)
                .Select(g => new RegionSummary(
                    SeoText.TitleCase(g.First().Region),
                    g.Key,
                    g.OrderBy(WineDisplay.Name).ToList(),
                    g.Max(w => w.UpdatedAt)))
                .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public async Task<RegionSummary?> RegionAsync(string slug)
        {
            var regions = await RegionsAsync();
            return regions.FirstOrDefault(r => r.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Same producer first, then same region, then same style of wine.</summary>
        public static IReadOnlyList<Wine> Related(Wine wine, IEnumerable<Wine> all)
        {
            var others = all.Where(w => w.Id != wine.Id).ToList();
            var producer = WineDisplay.ProducerSlug(wine);
            var region = SeoText.Slug(wine.Region);
            var tone = WineTone.CssClassFor(wine.Category);

            return others
                .Select(w => (Wine: w, Score:
                    (producer.Length > 0 && WineDisplay.ProducerSlug(w) == producer ? 4 : 0)
                    + (region.Length > 0 && SeoText.Slug(w.Region) == region ? 2 : 0)
                    + (WineTone.CssClassFor(w.Category) == tone ? 1 : 0)))
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenBy(x => WineDisplay.Name(x.Wine))
                .Take(RelatedWineCount)
                .Select(x => x.Wine)
                .ToList();
        }

        /// <summary>
        /// One-off upkeep at startup: gives every wine a slug and an UpdatedAt, gives uploaded images
        /// a WebP copy named after the wine, and records image sizes. Safe to run on every start.
        /// </summary>
        public async Task BackfillAsync()
        {
            var all = (await _wines.GetAllAsync()).ToList();
            foreach (var wine in all)
            {
                var changed = WineSlugs.Apply(wine, all);

                if (wine.UpdatedAt is null)
                {
                    wine.UpdatedAt = DateTime.UtcNow;
                    changed = true;
                }

                if (await _images.RenameLegacyAsync(wine) is { } renamed)
                {
                    wine.ImageUrl = renamed.Url;
                    wine.ImageWidth = renamed.Width;
                    wine.ImageHeight = renamed.Height;
                    changed = true;
                }

                if (wine.ImageWidth is null && TryReadImageSize(wine.ImageUrl, out var width, out var height))
                {
                    wine.ImageWidth = width;
                    wine.ImageHeight = height;
                    changed = true;
                }

                if (changed)
                {
                    await _wines.UpdateAsync(wine);
                }
            }
        }

        private bool TryReadImageSize(string? imageUrl, out int width, out int height)
        {
            width = 0;
            height = 0;

            var path = AppDataPaths.WineImagePath(_env, imageUrl);
            if (path is null || !File.Exists(path))
            {
                return false;
            }

            try
            {
                var info = Image.Identify(path);
                width = info.Width;
                height = info.Height;
                return true;
            }
            catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or IOException)
            {
                _logger.LogWarning(ex, "Could not read the size of wine image {ImageUrl}", imageUrl);
                return false;
            }
        }

        private static ProducerSummary ToProducer(string slug, IReadOnlyList<Wine> wines, IReadOnlyList<Producer> records)
        {
            var record = records.FirstOrDefault(r =>
                ProducerRepository.SlugOf(r).Equals(slug, StringComparison.OrdinalIgnoreCase));

            var commonRegion = wines
                .Where(w => !string.IsNullOrWhiteSpace(w.Region))
                .GroupBy(w => SeoText.TitleCase(w.Region))
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault();

            var updated = new[] { record?.UpdatedAt, wines.Max(w => w.UpdatedAt) }.Max();

            return new ProducerSummary(
                Name: record?.Name is { Length: > 0 } name ? name : WineDisplay.Producer(wines[0]),
                Slug: slug,
                Region: string.IsNullOrWhiteSpace(record?.Region) ? commonRegion : record.Region,
                Description: record?.Description,
                Website: record?.Website,
                LogoUrl: record?.LogoUrl,
                Wines: wines.OrderBy(WineDisplay.Name).ToList(),
                UpdatedAt: updated);
        }
    }
}
