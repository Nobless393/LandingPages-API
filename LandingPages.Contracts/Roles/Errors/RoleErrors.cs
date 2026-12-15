using LandingPages.Domain.Common.Result;

namespace LandingPages.Contracts.Roles.Errors
{
    public class RoleErrors
    {
        public static Error RolNotFound
            => Error.BadRequest("El rol no existe.");
    }
}
