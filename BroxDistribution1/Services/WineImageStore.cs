using BroxDistribution.Models;
using BroxDistribution.Seo;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace BroxDistribution.Services
{
    public sealed record SavedImage(string Url, int Width, int Height);

    public sealed record ImageSaveResult(SavedImage? Image, string? Error)
    {
        public static ImageSaveResult Failed(string error) => new(null, error);
    }

    /// <summary>
    /// Stores uploaded bottle photos in App_Data/images/wines as WebP named after the wine,
    /// e.g. chianti-classico-docg-convino.webp. The original upload is kept next to it.
    /// </summary>
    public sealed class WineImageStore
    {
        private const long MaxUploadBytes = 5 * 1024 * 1024;
        private const int MaxEdgePixels = 1600;
        private const int WebpQuality = 82;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        private readonly IWebHostEnvironment _env;
        private readonly ILogger<WineImageStore> _logger;

        public WineImageStore(IWebHostEnvironment env, ILogger<WineImageStore> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task<ImageSaveResult> SaveAsync(IFormFile upload, Wine wine)
        {
            var extension = Path.GetExtension(upload.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return ImageSaveResult.Failed("Invalid image format. Allowed: JPG, PNG, WEBP, GIF.");
            }

            if (upload.Length is 0 or > MaxUploadBytes)
            {
                return ImageSaveResult.Failed("Image size must be between 1 byte and 5 MB.");
            }

            var folder = AppDataPaths.WineImagesFolder(_env);
            Directory.CreateDirectory(folder);
            var baseName = UniqueBaseName(folder, FileBaseName(wine));

            try
            {
                await using (var original = File.Create(Path.Combine(folder, $"{baseName}-original{extension}")))
                {
                    await upload.CopyToAsync(original);
                }

                await using var input = upload.OpenReadStream();
                using var image = await Image.LoadAsync(input);
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Mode = ResizeMode.Max,
                    Size = new Size(MaxEdgePixels, MaxEdgePixels),
                }));

                await image.SaveAsWebpAsync(Path.Combine(folder, baseName + ".webp"), new WebpEncoder { Quality = WebpQuality });

                return new ImageSaveResult(
                    new SavedImage(AppDataPaths.WineImageUrlPrefix + baseName + ".webp", image.Width, image.Height),
                    Error: null);
            }
            catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException)
            {
                _logger.LogWarning(ex, "Rejected an upload for wine {WineId} that is not a readable image", wine.Id);
                DeleteFiles(folder, baseName);
                return ImageSaveResult.Failed("That file is not a readable image.");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Could not store the image for wine {WineId}", wine.Id);
                DeleteFiles(folder, baseName);
                return ImageSaveResult.Failed("The image could not be saved. Please try again.");
            }
        }

        /// <summary>
        /// For images uploaded before SEO file names: writes a WebP copy named after the wine and
        /// returns it. The old file stays, so any old URL still resolves. Null when nothing to do.
        /// </summary>
        public async Task<SavedImage?> RenameLegacyAsync(Wine wine)
        {
            var source = AppDataPaths.WineImagePath(_env, wine.ImageUrl);
            if (source is null || !File.Exists(source))
            {
                return null;
            }

            var desired = FileBaseName(wine);
            var current = Path.GetFileNameWithoutExtension(source);
            if (current.StartsWith(desired, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var folder = Path.GetDirectoryName(source)!;
            var baseName = UniqueBaseName(folder, desired);
            try
            {
                using var image = await Image.LoadAsync(source);
                image.Mutate(x => x.Resize(new ResizeOptions { Mode = ResizeMode.Max, Size = new Size(MaxEdgePixels, MaxEdgePixels) }));
                await image.SaveAsWebpAsync(Path.Combine(folder, baseName + ".webp"), new WebpEncoder { Quality = WebpQuality });
                return new SavedImage(AppDataPaths.WineImageUrlPrefix + baseName + ".webp", image.Width, image.Height);
            }
            catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or IOException)
            {
                _logger.LogWarning(ex, "Could not rename the image of wine {WineId}", wine.Id);
                return null;
            }
        }

        /// <summary>Deletes an image this store owns (and its kept original). Other URLs are ignored.</summary>
        public void DeleteOwned(string? imageUrl)
        {
            var path = AppDataPaths.WineImagePath(_env, imageUrl);
            if (path is null)
            {
                return;
            }

            DeleteFiles(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path));
        }

        private static string FileBaseName(Wine wine)
        {
            var name = SeoText.Slug(wine.Name);
            var producer = SeoText.Slug(wine.Brand);
            var combined = string.Join('-', new[] { name, producer }.Where(p => p.Length > 0));
            return combined.Length > 0 ? combined : $"wine-{wine.Id}";
        }

        private static string UniqueBaseName(string folder, string desired)
        {
            var candidate = desired;
            for (var n = 2; File.Exists(Path.Combine(folder, candidate + ".webp")); n++)
            {
                candidate = $"{desired}-{n}";
            }

            return candidate;
        }

        private void DeleteFiles(string folder, string baseName)
        {
            try
            {
                foreach (var file in Directory.EnumerateFiles(folder, baseName + ".*")
                             .Concat(Directory.EnumerateFiles(folder, baseName + "-original.*")))
                {
                    File.Delete(file);
                }
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Could not delete wine image files {BaseName}", baseName);
            }
        }
    }
}
