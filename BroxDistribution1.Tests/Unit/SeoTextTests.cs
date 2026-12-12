using BroxDistribution.Seo;

namespace BroxDistribution1.Tests.Unit;

public sealed class SeoTextTests
{
    [Theory]
    [InlineData("Côtes de Provence Rosé", "cotes-de-provence-rose")]
    [InlineData("  CHIANTI CLASSICO DOCG ", "chianti-classico-docg")]
    [InlineData("Barbera d'Asti", "barbera-d-asti")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Slug_StripsAccentsAndJoinsWithHyphens(string? input, string expected)
    {
        Assert.Equal(expected, SeoText.Slug(input));
    }

    [Theory]
    [InlineData("CHIANTI CLASSICO DOCG", "Chianti Classico DOCG")]
    [InlineData("chianti riserva", "Chianti Riserva")]
    [InlineData("BARBERA D'ASTI", "Barbera d'Asti")]
    [InlineData("VINO NOBILE DI MONTEPULCIANO", "Vino Nobile di Montepulciano")]
    [InlineData("Pinot Grigio delle Venezie", "Pinot Grigio delle Venezie")]
    public void TitleCase_FixesShoutingOrLowerCaseNames(string input, string expected)
    {
        Assert.Equal(expected, SeoText.TitleCase(input));
    }

    [Fact]
    public void Title_ReturnsFirstCandidateThatFits()
    {
        var longest = new string('a', 70);
        var title = SeoText.Title(longest, "Short Title | Brox");

        Assert.Equal("Short Title | Brox", title);
    }

    [Fact]
    public void Title_CutsLastCandidateAtWordWhenNoneFit()
    {
        var words = string.Join(' ', Enumerable.Repeat("Sangiovese", 10));

        var title = SeoText.Title(words);

        Assert.True(title.Length <= SeoText.MaxTitleLength);
        Assert.False(title.EndsWith(' '));
    }

    [Fact]
    public void Description_IsCutTo155Characters()
    {
        var text = string.Join(' ', Enumerable.Repeat("Tuscan wine for restaurants.", 20));

        var description = SeoText.Description(text);

        Assert.True(description.Length <= SeoText.MaxDescriptionLength);
    }
}
