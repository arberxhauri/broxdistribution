using System.ComponentModel.DataAnnotations;

namespace BroxDistribution.Models
{
    public class Wine
    {
        public int Id { get; set; }

        [Required, StringLength(128)]
        public string Name { get; set; } = "";

        [Required, StringLength(128)]
        public string Brand { get; set; } = "";

        [Required, StringLength(64)]
        public string Category { get; set; } = "";

        [StringLength(64)]
        public string? Country { get; set; }

        [StringLength(64)]
        public string? Region { get; set; }

        [StringLength(64)]
        public string? Grape { get; set; }

        public int? Year { get; set; }

        [Range(0, 100)]
        public decimal AlcoholPercentage { get; set; }

        [StringLength(256)]
        public string? ImageUrl { get; set; }   // <-- nullable

        [StringLength(1024)]
        public string? Description { get; set; } // <-- nullable
        
        public string? TastingNotesJson { get; set; }

        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // ---- SEO and trade details. Year above is the vintage. ----

        /// <summary>URL name, e.g. "chianti-classico-docg". Assigned automatically; see WineSlugs.</summary>
        [StringLength(160)]
        public string? Slug { get; set; }

        /// <summary>Slugs the wine had before a rename, so old links redirect to the new one.</summary>
        public List<string> PreviousSlugs { get; set; } = new();

        /// <summary>Last change, used for the sitemap's lastmod.</summary>
        public DateTime? UpdatedAt { get; set; }

        [Range(50, 20000)]
        public int? BottleSizeMl { get; set; }

        [Range(1, 120)]
        public int? CaseSize { get; set; }

        [StringLength(300)]
        public string? FoodPairing { get; set; }

        [StringLength(100)]
        public string? ServingTemperature { get; set; }

        [StringLength(1000)]
        public string? Vinification { get; set; }

        [StringLength(500)]
        public string? Awards { get; set; }

        /// <summary>Long description in Markdown (300–500 words recommended). Raw HTML is not rendered.</summary>
        [StringLength(8000)]
        public string? LongDescription { get; set; }

        /// <summary>Pixel size of the uploaded image, for width/height attributes.</summary>
        public int? ImageWidth { get; set; }
        public int? ImageHeight { get; set; }
    }
}