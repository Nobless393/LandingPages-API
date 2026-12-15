namespace LandingPages.Contracts.Users.Auth
{
    /// <param name="TemporaryPassword">
    /// Contraseña temporal. Se muestra solo una vez: el administrador se la entrega al usuario,
    /// que debe cambiarla con POST /api/v1/auth/change-password.
    /// </param>
    public sealed record RegisterUserResponse(Guid UserId, string UserName, string TemporaryPassword);
}
