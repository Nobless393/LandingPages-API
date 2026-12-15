using LandingPages.Domain.Common.Result;

namespace LandingPages.Contracts.Product.Errors
{
    public class ProductErrors
    {
        public static Error ProductNotFound
            => Error.NotFound("Producto no encontrado.");
        public static Error ProductAlreadyExist
            => Error.Conflict("Ya existe un producto con ese nombre.");

        public static Error ProductAlreadyAssigned
            => Error.BadRequest("Producto ya asignado a una campaña.");
        public static Error ProducNotAssigned
            => Error.BadRequest("Producto no asignado a una campaña.");
    }
}
