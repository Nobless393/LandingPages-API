using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Domain.Common.Result;
using Microsoft.AspNetCore.Http;

namespace LandingPages.Application.Common
{
    public class FileValidator : IFileValidator
    {
        public const long MaxFileSize = 3 * 1024 * 1024; // 3 MB
        public const int MaxDimension = 1200;            // píxeles (exclusivo)

        private static readonly Dictionary<string, ImageFormat> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = ImageFormat.Png,
            [".jpg"] = ImageFormat.Jpeg,
            [".jpeg"] = ImageFormat.Jpeg,
            [".webp"] = ImageFormat.WebP
        };

        public Result ValidateImage(IFormFile? imageFile)
        {
            // La imagen es opcional.
            if (imageFile is null || imageFile.Length == 0)
                return Result.Success();

            if (imageFile.Length > MaxFileSize)
                return LandingErrors.ImageWeightNotAllowed;

            var extension = Path.GetExtension(imageFile.FileName);
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.TryGetValue(extension, out var expectedFormat))
                return LandingErrors.ImageExtensionNotAllowed;

            using var stream = imageFile.OpenReadStream();
            var header = ImageHeaderReader.Read(stream);

            // El contenido real tiene que ser una imagen y coincidir con la extensión
            // (un .png que en realidad es HTML o un .jpg que es un PNG se rechazan).
            if (header is null || header.Format != expectedFormat)
                return LandingErrors.InvalidImageFile;

            if (header.Width >= MaxDimension || header.Height >= MaxDimension)
                return LandingErrors.ImageDimensionsNotAllowed;

            return Result.Success();
        }
    }
}
