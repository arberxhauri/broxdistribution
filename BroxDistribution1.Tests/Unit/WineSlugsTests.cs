using BroxDistribution.Models;
using BroxDistribution.Seo;

namespace BroxDistribution1.Tests.Unit;

public sealed class WineSlugsTests
{
    [Fact]
    public void Apply_AssignsSlugFromName()
    {
        var wine = new Wine { Id = 1, Name = "Chianti Riserva DOCG" };

        var changed = WineSlugs.Apply(wine, new[] { wine });

        Assert.True(changed);
        Assert.Equal("chianti-riserva-docg", wine.Slug);
    }

    [Fact]
    public void Apply_MakesSlugUniqueAgainstOtherWines()
    {
        var first = new Wine { Id = 1, Name = "Chianti", Slug = "chianti" };
        var second = new Wine { Id = 2, Name = "Chianti" };

        WineSlugs.Apply(second, new[] { first, second });

        Assert.Equal("chianti-2", second.Slug);
    }

    [Fact]
    public void Apply_KeepsOldSlugAsPreviousWhenRenamed()
    {
        var wine = new Wine { Id = 1, Name = "Chianti Classico", Slug = "chianti" };

        var changed = WineSlugs.Apply(wine, new[] { wine });

        Assert.True(changed);
        Assert.Equal("chianti-classico", wine.Slug);
        Assert.Contains("chianti", wine.PreviousSlugs);
    }

    [Fact]
    public void Apply_LeavesMatchingSlugAlone()
    {
        var wine = new Wine { Id = 1, Name = "Chianti", Slug = "chianti-2" };

        Assert.False(WineSlugs.Apply(wine, new[] { wine }));
        Assert.Equal("chianti-2", wine.Slug);
    }
}
