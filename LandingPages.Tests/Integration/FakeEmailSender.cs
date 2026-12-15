using System.Collections.Concurrent;
using LandingPages.Application.Interfaces;

namespace LandingPages.Tests
{
    /// <summary>Sustituye al SMTP en los tests: guarda los correos en memoria para comprobarlos.</summary>
    public sealed class FakeEmailSender : IEmailSender
    {
        public sealed record SentEmail(IReadOnlyCollection<string> To, string Subject, string HtmlBody);

        public ConcurrentQueue<SentEmail> Sent { get; } = new();

        public Task<bool> SendAsync(IReadOnlyCollection<string> to, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            Sent.Enqueue(new SentEmail(to.ToList(), subject, htmlBody));
            return Task.FromResult(true);
        }
    }
}
