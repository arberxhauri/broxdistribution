using BroxDistribution.Models;
using BroxDistribution.Seo;
using Microsoft.Extensions.Options;

namespace BroxDistribution1.Tests.Unit;

public sealed class PageSeoTests
{
    private static readonly PageSeo Seo = new(new SiteUrls(Options.Create(new SiteOptions())));

    public static IEnumerable<object[]> StaticPages() => new[]
    {
        new object[] { PageSeo.Home() },
        new object[] { PageSeo.WineList() },
        new object[] { PageSeo.Contact() },
        new object[] { PageSeo.Producers() },
        new object[] { PageSeo.Guides() },
        new object[] { PageSeo.Privacy() },
    };

    [Theory]
    [MemberData(nameof(StaticPages))]
    public void StaticPages_FitTitleAndDescriptionLimits(SeoModel seo)
    {
        Assert.InRange(seo.Title.Length, 1, SeoText.MaxTitleLength);
        Assert.InRange(seo.Description.Length, 1, SeoText.MaxDescriptionLength);
    }

    [Fact]
    public void EditablePages_DefaultCopyFitsLimits()
    {
        foreach (var copy in BroxDistribution.Services.ContentPages.All)
        {
            Assert.True(copy.Title.Length <= SeoText.MaxTitleLength, copy.Key);
            Assert.True(copy.Description.Length <= SeoText.MaxDescriptionLength, copy.Key);
        }
    }

    [Theory]
    [InlineData("CHIANTI CLASSICO DOCG", "Convino", "Chianti Classico DOCG – Convino | Wholesale UK | Brox")]
    [InlineData("Vino Nobile di Montepulciano Riserva DOCG", "Fattoria Molto Lunga", "Vino Nobile di Montepulciano Riserva DOCG | Brox")]
    public void Wine_UsesLongestTitleThatFits(string name, string producer, string expected)
    {
        var wine = new Wine { Id = 1, Name = name, Brand = producer, Category = "Red Wine", Slug = "x", Region = "Tuscany", Grape = "Sangiovese" };

        var seo = Seo.Wine(wine);

        Assert.Equal(expected, seo.Title);
        Assert.True(seo.Description.Length <= SeoText.MaxDescriptionLength);
        Assert.Equal("/wines/x", seo.CanonicalPath);
        Assert.Equal("https://broxdistribution.co.uk/images/og-default.jpg", seo.OgImage);
    }
}
