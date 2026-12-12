namespace BroxDistribution.Helpers
{
    /// <summary>One step on a sommelier's colour chart, e.g. "Garnet".</summary>
    public sealed record WineColour(string Name, string Hex);

    /// <summary>A style group on the home page colour chart, linked to the matching search.</summary>
    public sealed record ColourStyle(string Label, string Search, string Tone, IReadOnlyList<WineColour> Scale);

    /// <summary>Sommelier colour charts per wine style, shown on the home page.</summary>
    public static class WineColours
    {
        private static readonly WineColour[] WhiteScale =
        {
            new("Lemon green", "#e4e2a4"),
            new("Pale lemon", "#ecdc8c"),
            new("Straw", "#e2c463"),
            new("Gold", "#d3a23a"),
            new("Amber", "#b5741f"),
        };

        private static readonly WineColour[] RoseScale =
        {
            new("Pale pink", "#f2c6c4"),
            new("Salmon", "#eb9f8d"),
            new("Coral", "#df7b6b"),
            new("Onion skin", "#c97a52"),
        };

        private static readonly WineColour[] RedScale =
        {
            new("Purple", "#4a1431"),
            new("Ruby", "#8c1a2b"),
            new("Garnet", "#782a28"),
            new("Tawny", "#8e4b27"),
        };

        private static readonly WineColour[] SweetScale =
        {
            new("Gold", "#d6a43a"),
            new("Amber", "#bc781f"),
            new("Tawny", "#984c1c"),
            new("Mahogany", "#5c2614"),
        };

        /// <summary>The style groups shown on the home page, lightest first.</summary>
        public static IReadOnlyList<ColourStyle> Spectrum { get; } = new[]
        {
            new ColourStyle("White", "White", "tone-white", WhiteScale),
            new ColourStyle("Rosé", "Rosé", "tone-rose", RoseScale),
            new ColourStyle("Red", "Red", "tone-red", RedScale),
            new ColourStyle("Sweet", "Dessert", "tone-dessert", SweetScale),
        };
    }
}
