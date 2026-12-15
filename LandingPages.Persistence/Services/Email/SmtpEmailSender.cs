using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LandingPages.Persistence.Services.Email
{
    public class SmtpEmailSender(
        IOptions<SmtpSettings> options,
        ILogger<SmtpEmailSender> logger) : IEmailSender
    {
        private readonly SmtpSettings _settings = options.Value;
        private readonly ILogger<SmtpEmailSender> _logger = logger;

        public async Task<bool> SendAsync(
            IReadOnlyCollection<string> to,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default)
        {
            if (to.Count == 0)
                return false;

            if (!_settings.IsConfigured)
            {
                _logger.LogInformation(
                    "SMTP no configurado: no se envía el correo '{Subject}' a {RecipientCount} destinatario(s).",
                    subject, to.Count);
                return false;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
            foreach (var address in to)
                message.Bcc.Add(MailboxAddress.Parse(address));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            try
            {
                using var client = new SmtpClient();
                var socketOptions = _settings.UseStartTls
                    ? SecureSocketOptions.StartTls
                    : SecureSocketOptions.SslOnConnect;

                await client.ConnectAsync(_settings.Host, _settings.Port, socketOptions, cancellationToken);

                if (!string.IsNullOrWhiteSpace(_settings.UserName))
                    await client.AuthenticateAsync(_settings.UserName, _settings.Password, cancellationToken);

                await client.SendAsync(message, cancellationToken);
                await client.DisconnectAsync(true, cancellationToken);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Un fallo de correo nunca debe tumbar la petición: se registra y se continúa.
                _logger.LogError(ex, "No se pudo enviar el correo '{Subject}'.", subject);
                return false;
            }
        }
    }
}
