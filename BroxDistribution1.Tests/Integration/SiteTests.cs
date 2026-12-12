using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BroxDistribution.Seo;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BroxDistribution1.Tests.Integration;

public sealed partial class SiteTests : IClassFixture<SiteFactory>
{
    private readonly HttpClient _client;

    public SiteTests(SiteFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    public static IEnumerable<object[]> PublicPages() => new[]
    {
        "/", "/wines", "/wines/chianti-classico-docg", "/wines/vermentino-toscana-igt", "/contact",
        "/producers", "/producers/convino", "/regions/tuscany", "/about", "/services/horeca",
        "/services/retail", "/services/logistics", "/guides", "/privacy", "/contact/thank-you",
    }.Select(p => new object[] { p });

    [Theory]
    [MemberData(nameof(PublicPages))]
    public async Task Page_HasValidHead(string path)
    {
        var html = await GetHtml(path);

        var title = WebUtility.HtmlDecode(TitleTag().Match(html).Groups[1].Value);
        var description = WebUtility.HtmlDecode(DescriptionTag().Match(html).Groups[1].Value);
        Assert.InRange(title.Length, 1, SeoText.MaxTitleLength);
        Assert.InRange(description.Length, 1, SeoText.MaxDescriptionLength);
        Assert.Contains("<html lang=\"en-GB\">", html);

        var canonical = CanonicalTag().Match(html);
        if (path != "/contact/thank-you")
        {
            Assert.True(canonical.Success, "missing canonical");
            Assert.StartsWith("https://broxdistribution.co.uk/", canonical.Groups[1].Value);
            Assert.DoesNotContain("?", canonical.Groups[1].Value);
        }
    }

    [Theory]
    [MemberData(nameof(PublicPages))]
    public async Task Page_HasOneH1AndNoSkippedHeadingLevels(string path)
    {
        var html = await GetHtml(path);
        var levels = HeadingTag().Matches(html).Select(m => int.Parse(m.Groups[1].Value)).ToList();

        Assert.Equal(1, levels.Count(l => l == 1));
        var previous = 0;
        foreach (var level in levels)
        {
            Assert.True(level <= previous + 1, $"h{previous} is followed by h{level}");
            previous = level;
        }
    }

    [Theory]
    [MemberData(nameof(PublicPages))]
    public async Task Page_HasNoPlaceholdersWrongPhoneOrOtherMarkets(string path)
    {
        var html = await GetHtml(path);

        Assert.DoesNotContain("TODO", html);
        Assert.DoesNotContain("31864", html.Replace("313864", ""));
        Assert.DoesNotContain("Albania", html, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(PublicPages))]
    public async Task Page_JsonLdParsesAndIncludesBusiness(string path)
    {
        var html = await GetHtml(path);
        var blocks = JsonLdTag().Matches(html).Select(m => JsonDocument.Parse(m.Groups[1].Value).RootElement).ToList();

        Assert.Contains(blocks, b => b.GetProperty("@type").GetString() == "WholesaleStore");
        Assert.All(blocks, b => Assert.DoesNotContain("null", b.GetRawText()));
    }

    [Fact]
    public async Task WinePage_HasProductAndBreadcrumbJsonLd()
    {
        var html = await GetHtml("/wines/chianti-classico-docg");
        var types = JsonLdTag().Matches(html)
            .Select(m => JsonDocument.Parse(m.Groups[1].Value).RootElement.GetProperty("@type").GetString())
            .ToList();

        Assert.Contains("Product", types);
        Assert.Contains("BreadcrumbList", types);
        Assert.Contains("Chianti Classico DOCG – Convino", WebUtility.HtmlDecode(html));
        Assert.Contains("href=\"/contact?wine=chianti-classico-docg\"", html);
    }

    [Theory]
    [InlineData("/Products", "/wines")]
    [InlineData("/products/index", "/wines")]
    [InlineData("/Products/Details/1", "/wines/chianti-classico-docg")]
    [InlineData("/PRODUCTS/DETAILS/2", "/wines/vermentino-toscana-igt")]
    [InlineData("/Home/Contact", "/contact")]
    [InlineData("/Home/ContactSuccess", "/contact/thank-you")]
    [InlineData("/wines/chianti-classico", "/wines/chianti-classico-docg")]
    [InlineData("/Wines/Chianti-Classico-DOCG", "/wines/chianti-classico-docg")]
    public async Task OldUrl_RedirectsOnceWith301(string from, string to)
    {
        var response = await _client.GetAsync(from);

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(to, response.Headers.Location!.OriginalString);

        var target = await _client.GetAsync(to);
        Assert.Equal(HttpStatusCode.OK, target.StatusCode);
    }

    [Theory]
    [InlineData("/wines/not-a-wine")]
    [InlineData("/Products/Details/3")]
    [InlineData("/Products/Details/999")]
    [InlineData("/producers/nobody")]
    [InlineData("/services/catering")]
    [InlineData("/no-such-page")]
    public async Task UnknownPage_Returns404WithFriendlyPage(string path)
    {
        var response = await _client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page Not Found", html);
        Assert.Contains("noindex", html);
    }

    [Fact]
    public async Task Sitemap_ListsActiveWinesWithAbsoluteHttpsUrls()
    {
        var response = await _client.GetAsync("/sitemap.xml");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/xml", response.Content.Headers.ContentType!.MediaType);

        var xml = XDocument.Parse(await response.Content.ReadAsStringAsync());
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var locs = xml.Descendants(ns + "loc").Select(l => l.Value).ToList();

        Assert.All(locs, l => Assert.StartsWith("https://broxdistribution.co.uk/", l));
        Assert.Contains("https://broxdistribution.co.uk/wines/chianti-classico-docg", locs);
        Assert.Contains("https://broxdistribution.co.uk/wines/vermentino-toscana-igt", locs);
        Assert.Contains("https://broxdistribution.co.uk/producers/convino", locs);
        Assert.DoesNotContain(locs, l => l.Contains("old-wine"));
        Assert.Empty(xml.Descendants(ns + "changefreq"));
        Assert.Empty(xml.Descendants(ns + "priority"));
        Assert.Contains(xml.Descendants(ns + "lastmod"), d => d.Value == "2026-11-01");
    }

    [Fact]
    public async Task Contact_PrefillsWineFromSlug()
    {
        var html = await GetHtml("/contact?wine=chianti-classico-docg");

        Assert.Contains("Open a Trade Account", html);
        Assert.Contains("Wine: Chianti Classico DOCG", html);
        Assert.Contains("name=\"BusinessType\"", html);
        Assert.Contains("name=\"Postcode\"", html);
        Assert.Contains("name=\"website\"", html); // honeypot stays
    }

    [Fact]
    public async Task ThankYou_IsNotIndexed()
    {
        var html = await GetHtml("/contact/thank-you");

        Assert.Contains("noindex", html);
        Assert.Contains("data-track-on-load=\"contact_form_submit\"", html);
    }

    private async Task<string> GetHtml(string path)
    {
        var response = await _client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    [GeneratedRegex("<title>(.*?)</title>", RegexOptions.Singleline)]
    private static partial Regex TitleTag();

    [GeneratedRegex("<meta name=\"description\" content=\"(.*?)\"")]
    private static partial Regex DescriptionTag();

    [GeneratedRegex("<link rel=\"canonical\" href=\"(.*?)\"")]
    private static partial Regex CanonicalTag();

    [GeneratedRegex("<h([1-6])[\\s>]")]
    private static partial Regex HeadingTag();

    [GeneratedRegex("<script type=\"application/ld\\+json\">(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex JsonLdTag();
}
