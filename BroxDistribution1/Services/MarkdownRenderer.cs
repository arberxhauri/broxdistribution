using Markdig;
using Microsoft.AspNetCore.Html;

namespace BroxDistribution.Services
{
    /// <summary>
    /// Renders admin-written Markdown. Raw HTML in the source is escaped, not rendered,
    /// so page and guide text can never inject scripts or markup.
    /// </summary>
    public static class MarkdownRenderer
    {
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
            .DisableHtml()
            .UseAutoLinks()
            .UseEmphasisExtras()
            .UseListExtras()
            .Build();

        /// <summary>
        /// Renders Markdown for a page body. A "# " heading becomes an h2, because the page already
        /// has its own h1 and must have only one.
        /// </summary>
        public static IHtmlContent Render(string? markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown))
            {
                return HtmlString.Empty;
            }

            // HTML in the source is escaped, so any <h1> here came from Markdown syntax.
            var html = Markdown.ToHtml(markdown, Pipeline)
                .Replace("<h1", "<h2", StringComparison.Ordinal)
                .Replace("</h1>", "</h2>", StringComparison.Ordinal);
            return new HtmlString(html);
        }

        /// <summary>The text without Markdown syntax, on one line, for meta descriptions.</summary>
        public static string PlainText(string? markdown) =>
            string.IsNullOrWhiteSpace(markdown)
                ? ""
                : string.Join(' ', Markdown.ToPlainText(markdown, Pipeline)
                    .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>Approximate word count, for the admin's length hint.</summary>
        public static int WordCount(string? markdown) =>
            string.IsNullOrWhiteSpace(markdown)
                ? 0
                : markdown.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }
}
