using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Domain.Common.Result;
using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;

namespace LandingPages.Application.Common
{
    public class FileValidator : IFileValidator
    {
        public Result ValidateImage(IFormFile? imageFile)
        {
            if (imageFile == null)
                return Result.Success();

            if (imageFile.Length == 0)
                return Result.Success();

            const long maxFileSize = 3 * 1024 * 1024; // 3 MB

            if (imageFile.Length > maxFileSize)
                return LandingErrors.ImageWeightNotAllowed;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(imageFile.FileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
                return LandingErrors.ImageExtensionNotAllowed;

            try
            {
                using var stream = imageFile.OpenReadStream();
                stream.Position = 0;
                var imageInfo = Image.Identify(stream);

                if (imageInfo.Width >= 1200 || imageInfo.Height >= 1200)
                    return LandingErrors.ImageDimensionsNotAllowed;
            }
            catch (Exception ex) when (ex is ImageFormatException or NotSupportedException or InvalidOperationException)
            {
                // El archivo tiene extensión de imagen pero su contenido no lo es.
                return LandingErrors.InvalidImageFile;
            }

            return Result.Success();
        }
    }
}
