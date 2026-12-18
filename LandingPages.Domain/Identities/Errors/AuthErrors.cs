using LandingPages.Domain.Common.Result;

namespace LandingPages.Domain.Identities.Errors
{
    public static class AuthErrors
    {
        // Mismo mensaje para usuario inexistente, inactivo o contraseña incorrecta:
        // así no se revela qué usuarios existen.
        public static Error InvalidCredentials
            => Error.Unauthorized("Usuario o contraseña incorrectos.");

        public static Error AccountLocked
            => Error.Unauthorized("Cuenta bloqueada temporalmente por intentos fallidos. Inténtalo más tarde.");

        public static Error InvalidRefreshToken
            => Error.Unauthorized("La sesión no es válida o ha expirado. Inicia sesión de nuevo.");

        public static Error UserNotFound
            => Error.NotFound("Usuario no encontrado.");

        public static Error RoleNotFound
            => Error.NotFound("Rol no encontrado.");

        public static Error UserNameAlreadyExist
            => Error.Conflict("Nombre de usuario ya se encuentra registrado.");

        public static Error EmailAlreadyExist
            => Error.Conflict("Email ya se encuentra registrado.");

        public static Error NotAuthenticated
            => Error.Unauthorized("Debes iniciar sesión.");

        public static Error Forbidden
            => Error.Forbidden("No tienes permiso para realizar esta acción.");

        public static Error LastActiveAdmin
            => Error.Conflict("Debe quedar al menos un administrador activo: no puedes desactivar ni quitar el rol al último.");

        public static Error ManagerCanOnlyManageAgents
            => Error.Forbidden("Un manager solo puede crear y editar usuarios con rol Agent.");
    }
}
