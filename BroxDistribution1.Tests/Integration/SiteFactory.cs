using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BroxDistribution1.Tests.Integration;

/// <summary>
/// Runs the real app against a throwaway App_Data folder holding three Italian wines:
/// two active (one renamed, so it has a previous slug) and one deleted.
/// </summary>
public sealed class SiteFactory : WebApplicationFactory<Program>
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "brox-tests-" + Guid.NewGuid().ToString("N"));

    public SiteFactory()
    {
        Directory.CreateDirectory(Path.Combine(_root, "App_Data"));
        File.WriteAllText(Path.Combine(_root, "App_Data", "wines.json"), WinesJson);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(WebHostDefaults.ContentRootKey, _root);
        builder.UseEnvironment("Production");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { /* best effort */ }
    }

    private const string WinesJson = """
    [
      { "Id": 1, "Name": "CHIANTI CLASSICO DOCG", "Brand": "Convino", "Category": "Red Wine", "Country": "Italy",
        "Region": "Tuscany", "Grape": "Sangiovese", "Year": 2021, "AlcoholPercentage": 13.5,
        "Description": "Cherry, violet and a savoury finish.", "IsDeleted": false,
        "Slug": "chianti-classico-docg", "PreviousSlugs": ["chianti-classico"], "UpdatedAt": "2026-11-01T10:00:00Z",
        "FoodPairing": "Pasta with ragù", "ServingTemperature": "16–18 °C" },
      { "Id": 2, "Name": "Vermentino Toscana IGT", "Brand": "Tiverso", "Category": "White Wine", "Country": "Italy",
        "Region": "Tuscany", "Grape": "Vermentino", "Year": 2023, "AlcoholPercentage": 12.5, "IsDeleted": false },
      { "Id": 3, "Name": "Old Wine", "Brand": "Alvero", "Category": "Red Wine", "Country": "Italy",
        "Region": "Tuscany", "IsDeleted": true }
    ]
    """;
}
