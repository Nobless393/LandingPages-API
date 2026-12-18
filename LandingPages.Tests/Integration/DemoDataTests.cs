using System.Net;
using System.Net.Http.Json;
using LandingPages.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace LandingPages.Tests
{
    /// <summary>Datos de ejemplo: solo con DemoData:Enabled y sin duplicarse.</summary>
    public class DemoDataTests(DemoDataApiFactory factory) : ApiTestBase(factory), IClassFixture<DemoDataApiFactory>
    {
        [Fact]
        public async Task Demo_data_is_created_on_startup()
        {
            var admin = await AsAdminAsync();

            var products = await ReadAsync(await admin.GetAsync("/api/v1/product/getproducts"));
            Assert.True(products.AsArray().Count >= 3);

            var campaigns = await ReadAsync(await admin.GetAsync("/api/v1/campaign/getcampaigns"));
            Assert.Contains(campaigns.AsArray(), c => !c!["isActive"]!.GetValue<bool>());

            var leads = await ReadAsync(await admin.GetAsync("/api/v1/lead/getleads"));
            Assert.True(leads.AsArray().Count >= 12);
            // Hay leads sin asignar y en varios estados.
            Assert.Contains(leads.AsArray(), l => l!["assignedTo"] is null);
            Assert.True(leads.AsArray().Select(l => l!["mangementLeadId"]!.GetValue<int>()).Distinct().Count() >= 5);
        }

        [Fact]
        public async Task Demo_landing_is_public_and_its_image_is_served()
        {
            var publicClient = Factory.CreateClient();
            publicClient.DefaultRequestHeaders.Add("X-Api-Key", ApiFactory.ApiKey);

            var landing = await ReadAsync(await publicClient.GetAsync("/api/v1/landing/landing-by-product/Ingles"));
            Assert.True(landing["isVisible"]!.GetValue<bool>());
            var image = landing["image"]!.GetValue<string>();

            var imageResponse = await Factory.CreateClient().GetAsync(image);
            AssertStatus(HttpStatusCode.OK, imageResponse);
            Assert.Equal("image/svg+xml", imageResponse.Content.Headers.ContentType!.MediaType);
        }

        [Theory]
        [InlineData(DemoDataSeeder.ManagerUser)]
        [InlineData(DemoDataSeeder.DesignerUser)]
        [InlineData(DemoDataSeeder.AgentUser)]
        public async Task Demo_users_can_log_in(string userName)
        {
            await LoginAsync(userName, DemoDataSeeder.DefaultPassword);
        }

        [Fact]
        public async Task Demo_agent_has_assigned_leads_with_history()
        {
            var agent = await AsUserAsync(DemoDataSeeder.AgentUser, DemoDataSeeder.DefaultPassword);
            var login = await LoginAsync(DemoDataSeeder.AgentUser, DemoDataSeeder.DefaultPassword);
            var userId = login["userId"]!.GetValue<string>();

            var mine = await ReadAsync(await agent.GetAsync($"/api/v1/lead/assigned/{userId}"));
            Assert.NotEmpty(mine.AsArray());
            var leadId = mine.AsArray()[0]!["leadId"]!.GetValue<string>();
            var history = await ReadAsync(await agent.GetAsync($"/api/v1/leadstatushistory/{leadId}"));
            Assert.NotEmpty(history.AsArray());
        }

        [Fact]
        public async Task Running_the_seeder_again_does_not_duplicate()
        {
            var admin = await AsAdminAsync();
            var before = (await ReadAsync(await admin.GetAsync("/api/v1/lead/getleads"))).AsArray().Count;

            using (var scope = Factory.Services.CreateScope())
                await DemoDataSeeder.SeedAsync(scope.ServiceProvider);

            var after = (await ReadAsync(await admin.GetAsync("/api/v1/lead/getleads"))).AsArray().Count;
            Assert.Equal(before, after);
        }
    }

    /// <summary>Sin DemoData:Enabled no se crea nada (es lo que pasa en producción y en el resto de pruebas).</summary>
    public class NoDemoDataTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        [Fact]
        public async Task Without_the_flag_there_is_no_demo_data()
        {
            var admin = await AsAdminAsync();
            var products = await ReadAsync(await admin.GetAsync("/api/v1/product/getproducts"));
            Assert.DoesNotContain(products.AsArray(), p => p!["name"]!.GetValue<string>() == "Ingles");
            var response = await Factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login",
                new { userName = DemoDataSeeder.ManagerUser, password = DemoDataSeeder.DefaultPassword });
            AssertStatus(HttpStatusCode.Unauthorized, response);
        }
    }
}
