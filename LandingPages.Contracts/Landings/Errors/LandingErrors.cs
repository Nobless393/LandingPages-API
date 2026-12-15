using LandingPages.Domain.Common.Result;

namespace LandingPages.Contracts.Landings.Errors
{
    public class LandingErrors
    {
        public static Error LandingNotFound
            => Error.NotFound("Landing no encontrada.");
        public static Error LandingAlreadyExist
            => Error.BadRequest("Ya existe una landing con el mismo nombre");
        public static Error LandingExistIsVisible
            => Error.BadRequest("Ya existe una landing visible.");

        public static Error ImageNotUploaded
            => Error.BadRequest("No se ha cargado una imagen");
        public static Error ImageWeightNotAllowed
            => Error.BadRequest("Peso imagen superior a 3MB");
        public static Error ImageDimensionsNotAllowed
            => Error.BadRequest("Dimensiones de la imagen superan los 1200 x 1200 pixeles");
        public static Error ImageExtensionNotAllowed
            => Error.BadRequest("Extensión de la imagen no válido. Solo permitidos .png, .jpg, .jpeg y .webp");
        public static Error LandingHasLeads
            => Error.Conflict("La landing tiene leads registrados y no se puede borrar. Ocúltala en su lugar.");

        public static Error InvalidImageFile
            => Error.BadRequest("Imagen no válida");
    }
}
