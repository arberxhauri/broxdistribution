using BroxDistribution.Repositories;
using BroxDistribution.Seo;

namespace BroxDistribution.Services
{
    /// <summary>An editable page with the admin's text where set and the built-in copy elsewhere.</summary>
    public sealed record ResolvedPage(PageCopy Copy, string Heading, string Description, string Body, DateTime? UpdatedAt);

    public sealed class ContentPages
    {
        private readonly PageContentRepository _pages;

        public ContentPages(PageContentRepository pages)
        {
            _pages = pages;
        }

        /// <summary>Every editable page, in the order the admin lists them.</summary>
        public static IReadOnlyList<PageCopy> All =>
            new[] { DefaultPageCopy.About }
                .Concat(DefaultPageCopy.ServiceSlugs.Select(s => DefaultPageCopy.Services[s]))
                .Append(DefaultPageCopy.Tuscany)
                .ToList();

        public static PageCopy? Find(string key) =>
            All.FirstOrDefault(p => p.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

        public async Task<ResolvedPage> GetAsync(PageCopy copy)
        {
            var stored = await _pages.GetByKeyAsync(copy.Key);
            return new ResolvedPage(
                copy,
                Heading: Pick(stored?.Heading, copy.Heading),
                Description: Pick(stored?.MetaDescription, copy.Description),
                Body: Pick(stored?.Body, copy.Body),
                UpdatedAt: stored?.UpdatedAt);
        }

        private static string Pick(string? custom, string fallback) =>
            string.IsNullOrWhiteSpace(custom) ? fallback : custom.Trim();
    }
}
