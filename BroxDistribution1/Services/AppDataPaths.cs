namespace BroxDistribution.Services
{
    /// <summary>Where App_Data lives, and how a public /media/wines/ URL maps to a file in it.</summary>
    public static class AppDataPaths
    {
        // Render's persistent disk, kept for the older deployment.
        private const string RenderAppDataPath = "/opt/render/project/src/App_Data";
        public const string WineImageUrlPrefix = "/media/wines/";

        public static string Root(IWebHostEnvironment env) =>
            Directory.Exists(RenderAppDataPath) ? RenderAppDataPath : Path.Combine(env.ContentRootPath, "App_Data");

        public static string WineImagesFolder(IWebHostEnvironment env) => Path.Combine(Root(env), "images", "wines");

        /// <summary>File path for a /media/wines/ URL, or null for any other URL. Blocks path traversal.</summary>
        public static string? WineImagePath(IWebHostEnvironment env, string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)
                || !imageUrl.StartsWith(WineImageUrlPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var fileName = Path.GetFileName(imageUrl);
            return string.IsNullOrWhiteSpace(fileName) ? null : Path.Combine(WineImagesFolder(env), fileName);
        }
    }
}
