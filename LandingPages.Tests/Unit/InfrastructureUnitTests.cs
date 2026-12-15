using LandingPages.Application.Common;
using LandingPages.Contracts.Settings;
using LandingPages.Domain.Entities;
using LandingPages.Persistence.Services.Email;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LandingPages.Tests.Unit
{
    public class SmtpEmailSenderTests
    {
        [Fact]
        public async Task Without_smtp_configured_it_does_not_send_or_fail()
        {
            var sender = new SmtpEmailSender(Options.Create(new SmtpSettings()), NullLogger<SmtpEmailSender>.Instance);
            Assert.False(await sender.SendAsync(["a@test.com"], "asunto", "<p>hola</p>"));
        }

        [Fact]
        public async Task Without_recipients_it_does_not_send()
        {
            var settings = new SmtpSettings { Host = "smtp.example.com", FromAddress = "no-reply@example.com" };
            var sender = new SmtpEmailSender(Options.Create(settings), NullLogger<SmtpEmailSender>.Instance);
            Assert.False(await sender.SendAsync([], "asunto", "<p>hola</p>"));
        }

        [Fact]
        public async Task Unreachable_server_is_logged_and_returns_false()
        {
            // Puerto 1 en localhost: la conexión falla de inmediato. La API no debe caerse por eso.
            var settings = new SmtpSettings { Host = "127.0.0.1", Port = 1, FromAddress = "no-reply@example.com" };
            var sender = new SmtpEmailSender(Options.Create(settings), NullLogger<SmtpEmailSender>.Instance);
            Assert.False(await sender.SendAsync(["a@test.com"], "asunto", "<p>hola</p>"));
        }
    }

    public class LandingImageStorageTests
    {
        [Fact]
        public async Task Saves_with_random_name_and_deletes()
        {
            var url = await LandingImageStorage.SaveAsync(FileValidatorTests.Png(20, 20, "mi foto.PNG"), CancellationToken.None);

            Assert.StartsWith("/Files/", url);
            Assert.EndsWith(".png", url);
            Assert.DoesNotContain("mi foto", url);

            var path = Path.Combine(Directory.GetCurrentDirectory(), "Files", Path.GetFileName(url));
            Assert.True(File.Exists(path));

            LandingImageStorage.Delete(url);
            Assert.False(File.Exists(path));
        }

        [Fact]
        public void Delete_never_leaves_the_files_folder()
        {
            var outside = Path.Combine(Directory.GetCurrentDirectory(), "no-borrar.txt");
            File.WriteAllText(outside, "x");
            try
            {
                LandingImageStorage.Delete("/Files/../no-borrar.txt");
                LandingImageStorage.Delete("../no-borrar.txt");
                LandingImageStorage.Delete(null);
                Assert.True(File.Exists(outside));
            }
            finally
            {
                File.Delete(outside);
            }
        }
    }

    public class LeadStatusCatalogTests
    {
        [Fact]
        public void Has_the_eight_statuses_with_names()
        {
            Assert.Equal(8, LeadStatus.Names.Count);
            Assert.All(Enumerable.Range(1, 8), id => Assert.True(LeadStatus.Exists(id)));
            Assert.True(LeadStatus.IsClosed(LeadStatus.Won));
            Assert.True(LeadStatus.IsClosed(LeadStatus.Lost));
            Assert.False(LeadStatus.IsClosed(LeadStatus.Negotiation));
        }
    }
}
