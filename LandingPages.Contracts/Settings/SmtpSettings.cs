namespace LandingPages.Contracts.Settings
{
    public class SmtpSettings
    {
        public const string SectionName = "Smtp";

        /// <summary>Servidor SMTP, por ejemplo smtp.gmail.com. Vacío = no se envían correos (solo log).</summary>
        public string? Host { get; set; }

        public int Port { get; set; } = 587;

        public string? UserName { get; set; }

        public string? Password { get; set; }

        public string FromAddress { get; set; } = string.Empty;

        public string FromName { get; set; } = "LandingPages";

        /// <summary>true = STARTTLS (puerto 587). Para SSL directo usa el puerto 465.</summary>
        public bool UseStartTls { get; set; } = true;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
    }
}
