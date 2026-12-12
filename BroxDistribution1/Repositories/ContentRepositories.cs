using BroxDistribution.Models;
using BroxDistribution.Seo;
using BroxDistribution1.Repositories;

namespace BroxDistribution.Repositories
{
    public class ProducerRepository : JsonFileRepository<Producer>
    {
        public ProducerRepository(IWebHostEnvironment environment) : base(environment, "producers.json")
        {
        }

        public async Task<Producer?> GetBySlugAsync(string slug)
        {
            var producers = await GetAllAsync();
            return producers.FirstOrDefault(p => SlugOf(p).Equals(slug, StringComparison.OrdinalIgnoreCase));
        }

        public static string SlugOf(Producer producer) =>
            string.IsNullOrWhiteSpace(producer.Slug) ? SeoText.Slug(producer.Name) : producer.Slug;
    }

    public class PageContentRepository : JsonFileRepository<PageContent>
    {
        public PageContentRepository(IWebHostEnvironment environment) : base(environment, "pages.json")
        {
        }

        public async Task<PageContent?> GetByKeyAsync(string key)
        {
            var pages = await GetAllAsync();
            return pages.FirstOrDefault(p => p.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        }
    }

    public class GuideRepository : JsonFileRepository<Guide>
    {
        public GuideRepository(IWebHostEnvironment environment) : base(environment, "guides.json")
        {
        }

        public async Task<IReadOnlyList<Guide>> GetPublishedAsync()
        {
            var guides = await GetAllAsync();
            return guides
                .Where(g => g.IsPublished && !string.IsNullOrWhiteSpace(g.Slug))
                .OrderByDescending(g => g.PublishedAt ?? g.UpdatedAt ?? DateTime.MinValue)
                .ToList();
        }

        public async Task<Guide?> GetPublishedBySlugAsync(string slug)
        {
            var guides = await GetPublishedAsync();
            return guides.FirstOrDefault(g => string.Equals(g.Slug, slug, StringComparison.OrdinalIgnoreCase));
        }
    }
}
