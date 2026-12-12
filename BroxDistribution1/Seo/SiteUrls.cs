using Microsoft.Extensions.Options;

namespace BroxDistribution.Seo
{
    /// <summary>Builds absolute public URLs from configuration, never from the incoming request.</summary>
    public interface ISiteUrls
    {
        /// <summary>https://broxdistribution.co.uk + path. Absolute URLs are returned unchanged.</summary>
        string Absolute(string path);
    }

    public sealed class SiteUrls : ISiteUrls
    {
        private readonly string _baseUrl;

        public SiteUrls(IOptions<SiteOptions> options)
        {
            var baseUrl = options.Value.BaseUrl?.Trim().TrimEnd('/');
            if (string.IsNullOrEmpty(baseUrl)
                || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(
                    $"{SiteOptions.SectionName}:BaseUrl must be an absolute https URL, e.g. https://broxdistribution.co.uk.");
            }

            _baseUrl = baseUrl;
        }

        public string Absolute(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path == "/")
            {
                return _baseUrl + "/";
            }

            if (path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            return _baseUrl + (path.StartsWith('/') ? path : "/" + path);
        }
    }
}
