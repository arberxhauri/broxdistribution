using System.ComponentModel.DataAnnotations;

namespace BroxDistribution.Models
{
    /// <summary>
    /// Extra details for a producer page. Producers themselves come from the wines' Brand field;
    /// a record here only adds description, region, website and logo. Matched by slug.
    /// </summary>
    public class Producer
    {
        public int Id { get; set; }

        [Required, StringLength(128)]
        public string Name { get; set; } = "";

        [StringLength(160)]
        public string? Slug { get; set; }

        [StringLength(128)]
        public string? Region { get; set; }

        /// <summary>Markdown. Raw HTML is not rendered.</summary>
        [StringLength(8000)]
        public string? Description { get; set; }

        [Url, StringLength(256)]
        public string? Website { get; set; }

        [StringLength(256)]
        public string? LogoUrl { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// Editable copy for a fixed page, keyed by its path without the leading slash:
    /// "about", "services/horeca", "regions/tuscany". When absent the page shows its built-in copy.
    /// </summary>
    public class PageContent
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Key { get; set; } = "";

        /// <summary>Overrides the page's H1 when set.</summary>
        [StringLength(120)]
        public string? Heading { get; set; }

        /// <summary>Overrides the meta description when set.</summary>
        [StringLength(155)]
        public string? MetaDescription { get; set; }

        /// <summary>Markdown body. Raw HTML is not rendered.</summary>
        [Required, StringLength(20000)]
        public string Body { get; set; } = "";

        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>A trade guide published under /guides/{slug}.</summary>
    public class Guide
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Title { get; set; } = "";

        [StringLength(160)]
        public string? Slug { get; set; }

        /// <summary>One or two sentences; used for the listing and the meta description.</summary>
        [Required, StringLength(300)]
        public string Summary { get; set; } = "";

        /// <summary>Markdown. Raw HTML is not rendered.</summary>
        [Required, StringLength(40000)]
        public string Body { get; set; } = "";

        public bool IsPublished { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public List<int> RelatedWineIds { get; set; } = new();
    }
}
