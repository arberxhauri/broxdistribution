using System.Text.Json;
using BroxDistribution.Models;
using BroxDistribution.Seo;
using Microsoft.Extensions.Options;

namespace BroxDistribution1.Tests.Unit;

public sealed class StructuredDataTests
{
    private static readonly ISiteUrls Urls = new SiteUrls(Options.Create(new SiteOptions()));

    private static JsonElement Parse(object data) => JsonDocument.Parse(StructuredData.Serialize(data)).RootElement;

    private static void AssertNoNulls(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
                Assert.Fail("JSON-LD contains a null value");
                break;
            case JsonValueKind.String:
                Assert.False(string.IsNullOrWhiteSpace(element.GetString()), "JSON-LD contains an empty string");
                break;
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject()) AssertNoNulls(property.Value);
                break;
            case JsonValueKind.Array:
                Assert.True(element.GetArrayLength() > 0, "JSON-LD contains an empty array");
                foreach (var item in element.EnumerateArray()) AssertNoNulls(item);
                break;
        }
    }

    [Fact]
    public void Business_HasRequiredFieldsAndNoNulls()
    {
        var json = Parse(StructuredData.Business(new BusinessOptions(), Urls));

        Assert.Equal("WholesaleStore", json.GetProperty("@type").GetString());
        Assert.Equal("https://broxdistribution.co.uk/#business", json.GetProperty("@id").GetString());
        Assert.Equal("+447899313864", json.GetProperty("telephone").GetString());
        Assert.Equal(2, json.GetProperty("openingHoursSpecification").GetArrayLength());
        Assert.Equal("GB", json.GetProperty("address").GetProperty("addressCountry").GetString());
        AssertNoNulls(json);
    }

    [Fact]
    public void Business_OmitsEmptyAddressFields()
    {
        var json = Parse(StructuredData.Business(new BusinessOptions { StreetAddress = "", PostalCode = null }, Urls));
        var address = json.GetProperty("address");

        Assert.False(address.TryGetProperty("streetAddress", out _));
        Assert.False(address.TryGetProperty("postalCode", out _));
        Assert.False(json.TryGetProperty("sameAs", out _));
    }

    [Fact]
    public void Product_HasNameUrlAndSellerButNoOffers()
    {
        var wine = new Wine
        {
            Id = 1, Name = "CHIANTI CLASSICO DOCG", Brand = "Convino", Category = "Red Wine",
            Region = "Tuscany", Country = "Italy", Grape = "Sangiovese", Year = 2021,
            AlcoholPercentage = 13.5m, Slug = "chianti-classico-docg",
        };

        var json = Parse(StructuredData.Product(wine, Urls, "/media/wines/chianti.webp"));

        Assert.Equal("Product", json.GetProperty("@type").GetString());
        Assert.Equal("Chianti Classico DOCG", json.GetProperty("name").GetString());
        Assert.Equal("https://broxdistribution.co.uk/wines/chianti-classico-docg", json.GetProperty("url").GetString());
        Assert.Equal("https://broxdistribution.co.uk/media/wines/chianti.webp", json.GetProperty("image").GetString());
        Assert.Equal("https://broxdistribution.co.uk/#business", json.GetProperty("seller").GetProperty("@id").GetString());
        Assert.False(json.TryGetProperty("offers", out _));
        AssertNoNulls(json);
    }

    [Fact]
    public void Breadcrumbs_StartAtHomeWithAbsoluteUrls()
    {
        var trail = new[] { new Breadcrumb("Wines", "/wines"), new Breadcrumb("Chianti", "/wines/chianti") };

        var items = Parse(StructuredData.Breadcrumbs(trail, Urls)).GetProperty("itemListElement");

        Assert.Equal(3, items.GetArrayLength());
        Assert.Equal("https://broxdistribution.co.uk/", items[0].GetProperty("item").GetString());
        Assert.Equal(3, items[2].GetProperty("position").GetInt32());
    }

    [Fact]
    public void Serialize_EscapesScriptClosingTags()
    {
        var json = StructuredData.Serialize(StructuredData.Obj(("description", "</script><script>alert(1)</script>")));

        Assert.DoesNotContain("</script>", json);
    }
}
