using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace BroxDistribution.Seo
{
    /// <summary>One step of the visible breadcrumb trail; the same list feeds BreadcrumbList JSON-LD.</summary>
    public sealed record Breadcrumb(string Name, string Path);

    /// <summary>Everything the &lt;head&gt; needs for one page. Set by the action, rendered by _SeoHead.</summary>
    public sealed record SeoModel
    {
        public required string Title { get; init; }
        public required string Description { get; init; }

        /// <summary>Path only, no query string, e.g. "/wines/barolo".</summary>
        public required string CanonicalPath { get; init; }

        /// <summary>Path or absolute URL of a 1200×630 image; null uses the site default.</summary>
        public string? OgImage { get; init; }

        public string OgType { get; init; } = "website";

        /// <summary>True for pages that must stay out of search results (thank-you, errors).</summary>
        public bool NoIndex { get; init; }

        /// <summary>Home is implied; list the steps after it. Empty on the home page.</summary>
        public IReadOnlyList<Breadcrumb> Breadcrumbs { get; init; } = Array.Empty<Breadcrumb>();

        /// <summary>Page-specific JSON-LD objects (the business block is added by the layout).</summary>
        public IReadOnlyList<object> JsonLd { get; init; } = Array.Empty<object>();
    }

    public static class SeoViewData
    {
        private const string Key = "Seo";

        public static void SetSeo(this Controller controller, SeoModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            controller.ViewData[Key] = model;
            controller.ViewData["Title"] = model.Title;
        }

        public static SeoModel? GetSeo(this ViewDataDictionary viewData) => viewData[Key] as SeoModel;
    }
}
