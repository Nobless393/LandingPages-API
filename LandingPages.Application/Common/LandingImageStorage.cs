using Microsoft.AspNetCore.Http;

namespace LandingPages.Application.Common
{
    /// <summary>
    /// Guarda las imágenes de las landings en la carpeta "Files", que la API sirve en /Files.
    /// Los nombres se generan con un GUID: nunca se usa el nombre que envía el cliente.
    /// </summary>
    public static class LandingImageStorage
    {
        public const string FolderName = "Files";
        public const string PublicPrefix = "/Files/";

        private static string FolderPath => Path.Combine(Directory.GetCurrentDirectory(), FolderName);

        public static async Task<string> SaveAsync(IFormFile image, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(FolderPath);

            var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(FolderPath, fileName);

            await using var stream = new FileStream(filePath, FileMode.CreateNew);
            await image.CopyToAsync(stream, cancellationToken);

            return PublicPrefix + fileName;
        }

        /// <summary>Borra una imagen guardada previamente. Ignora rutas que no sean de la carpeta Files.</summary>
        public static void Delete(string? publicUrl)
        {
            if (string.IsNullOrWhiteSpace(publicUrl) || !publicUrl.StartsWith(PublicPrefix, StringComparison.Ordinal))
                return;

            var fileName = Path.GetFileName(publicUrl);
            var filePath = Path.Combine(FolderPath, fileName);

            if (File.Exists(filePath))
                File.Delete(filePath);
        }
    }
}
