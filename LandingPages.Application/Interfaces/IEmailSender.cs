namespace LandingPages.Application.Interfaces
{
    /// <summary>
    /// Envío de correos. La implementación por defecto usa SMTP (Gmail, Outlook, Brevo, etc.).
    /// Si no hay servidor SMTP configurado, los correos solo se registran en el log.
    /// </summary>
    public interface IEmailSender
    {
        /// <returns><c>true</c> si el correo se envió; <c>false</c> si no se pudo enviar o no hay SMTP configurado.</returns>
        Task<bool> SendAsync(
            IReadOnlyCollection<string> to,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default);
    }
}
