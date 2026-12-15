using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace LandingPages.Tests
{
    public class ApiTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        private Task<Setup> CreateProductCampaignAndLandingAsync(HttpClient admin) => CreateSetupAsync(admin);

        private new async Task<(Guid UserId, string Password)> CreateUserAsync(HttpClient admin, string roleName, int? campaignId)
        {
            var user = campaignId is int id
                ? await base.CreateUserAsync(admin, roleName, id)
                : await base.CreateUserAsync(admin, roleName);
            return (user.UserId, $"{user.UserName}|{user.Password}");
        }

        private static object NewLead(Guid? landingId = null, int? productId = null, string json = "{\"nombre\":\"Ana\",\"email\":\"ana@test.com\"}")
            => ApiTestBase.NewLead(landingId: landingId, productId: productId, json: json);

        // ---------- tests ----------

        [Fact]
        public async Task Health_endpoint_works()
        {
            var response = await Anonymous().GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Api_key_cannot_read_leads_or_users()
        {
            var client = WithApiKey();
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/lead/getleads")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/user/getallusers")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/campaign/getcampaigns")).StatusCode);
        }

        [Fact]
        public async Task Public_lead_requires_api_key()
        {
            var response = await Anonymous().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(productId: 1));
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Lead_is_saved_even_when_campaign_has_no_advisors()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateProductCampaignAndLandingAsync(admin);

            var response = await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(productId: setup.ProductId));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var lead = await ReadAsync(response);
            Assert.Equal(setup.CampaignId, lead["campaignId"]!.GetValue<int>());
            Assert.Equal(setup.LandingId, lead["landingId"]!.GetValue<Guid>());
            Assert.Equal(1, lead["mangementLeadId"]!.GetValue<int>());
        }

        [Fact]
        public async Task Public_lead_cannot_choose_assigned_user()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateProductCampaignAndLandingAsync(admin);

            var lead = new
            {
                landingId = setup.LandingId,
                assignedTo = Guid.NewGuid(),
                managementLeadId = 6,
                responseDataJson = "{\"nombre\":\"x\"}",
                hasAcceptedTerms = false
            };
            var response = await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", lead);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var body = await ReadAsync(response);
            Assert.Null(body["assignedTo"]);
            Assert.Equal(1, body["mangementLeadId"]!.GetValue<int>());
        }

        [Theory]
        [InlineData("esto no es json")]
        [InlineData("[1,2,3]")]
        public async Task Invalid_lead_json_returns_400(string json)
        {
            var admin = await AsAdminAsync();
            var setup = await CreateProductCampaignAndLandingAsync(admin);

            var response = await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(landingId: setup.LandingId, json: json));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Unknown_product_returns_400_instead_of_500()
        {
            var response = await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(productId: 999_999));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Agent_cannot_see_other_users_leads()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateProductCampaignAndLandingAsync(admin);
            var (_, agentCredentials) = await CreateUserAsync(admin, "Agent", setup.CampaignId);
            var parts = agentCredentials.Split('|');
            var agent = await AsUserAsync(parts[0], parts[1]);

            var adminId = (await ReadAsync(await admin.GetAsync("/api/v1/user/getallusers")))
                .AsArray().First(u => u!["userName"]!.GetValue<string>() == ApiFactory.AdminUser)!["userId"]!.GetValue<Guid>();

            Assert.Equal(HttpStatusCode.Forbidden, (await agent.GetAsync($"/api/v1/lead/assigned/{adminId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await agent.GetAsync("/api/v1/lead/getleads")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await agent.PutAsJsonAsync("/api/v1/lead/assign-user",
                new { leadId = Guid.NewGuid(), userId = adminId })).StatusCode);
        }

        [Fact]
        public async Task Agent_can_only_open_leads_assigned_to_them()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateProductCampaignAndLandingAsync(admin);
            var (agentId, credentials) = await CreateUserAsync(admin, "Agent", setup.CampaignId);
            var parts = credentials.Split('|');
            var agent = await AsUserAsync(parts[0], parts[1]);

            var created = await ReadAsync(await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(landingId: setup.LandingId)));
            var leadId = created["leadId"]!.GetValue<Guid>();

            Assert.Equal(HttpStatusCode.Forbidden, (await agent.GetAsync($"/api/v1/lead/{leadId}")).StatusCode);

            var assign = await admin.PutAsJsonAsync("/api/v1/lead/assign-user", new { leadId, userId = agentId });
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);

            Assert.Equal(HttpStatusCode.OK, (await agent.GetAsync($"/api/v1/lead/{leadId}")).StatusCode);

            // Gestión del lead siguiendo la máquina de estados.
            var toFollowUp = await agent.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                new { leadId, managementLeadId = 2, description = "Llamada inicial" });
            Assert.Equal(HttpStatusCode.Created, toFollowUp.StatusCode);

            var backToNew = await agent.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                new { leadId, managementLeadId = 1, description = "No permitido" });
            Assert.Equal(HttpStatusCode.BadRequest, backToNew.StatusCode);
        }

        [Fact]
        public async Task New_user_can_log_in_with_temporary_password_and_change_it()
        {
            var admin = await AsAdminAsync();
            var (_, credentials) = await CreateUserAsync(admin, "Designer", campaignId: null);
            var parts = credentials.Split('|');

            var user = await AsUserAsync(parts[0], parts[1]);
            var change = await user.PostAsJsonAsync("/api/v1/auth/change-password",
                new { currentPassword = parts[1], newPassword = "Nueva-Clave-123!" });
            Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

            await AsUserAsync(parts[0], "Nueva-Clave-123!");
        }

        [Fact]
        public async Task Login_locks_account_after_five_failures()
        {
            var admin = await AsAdminAsync();
            var (_, credentials) = await CreateUserAsync(admin, "Agent", campaignId: null);
            var parts = credentials.Split('|');

            for (var i = 0; i < 5; i++)
            {
                var wrong = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = parts[0], password = "mala" });
                Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
            }

            // Ni con la contraseña buena entra mientras está bloqueada.
            var locked = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = parts[0], password = parts[1] });
            Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
            Assert.Contains("bloqueada", await locked.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Unknown_user_and_wrong_password_return_same_message()
        {
            var unknown = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = "noexiste", password = "x" });
            var wrong = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = ApiFactory.AdminUser, password = "x-incorrecta" });

            Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
            Assert.Equal((await ReadAsync(unknown))["detail"]!.GetValue<string>(), (await ReadAsync(wrong))["detail"]!.GetValue<string>());
        }

        [Fact]
        public async Task Refresh_token_issues_new_session()
        {
            var login = await ReadAsync(await Anonymous().PostAsJsonAsync("/api/v1/auth/login",
                new { userName = ApiFactory.AdminUser, password = ApiFactory.AdminPassword }));

            var refresh = await Anonymous().PostAsJsonAsync("/api/v1/auth/refresh", new
            {
                accessToken = login["accessToken"]!.GetValue<string>(),
                refreshToken = login["refreshToken"]!.GetValue<string>()
            });
            Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);

            var reused = await Anonymous().PostAsJsonAsync("/api/v1/auth/refresh", new
            {
                accessToken = login["accessToken"]!.GetValue<string>(),
                refreshToken = login["refreshToken"]!.GetValue<string>()
            });
            Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode); // el refresh token antiguo ya no vale
        }

        [Fact]
        public async Task Deleting_missing_landing_returns_404_and_with_leads_returns_409()
        {
            var admin = await AsAdminAsync();
            Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/v1/landing/{Guid.NewGuid()}")).StatusCode);

            var setup = await CreateProductCampaignAndLandingAsync(admin);
            await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(landingId: setup.LandingId));

            Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/v1/landing/{setup.LandingId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/v1/campaign/{setup.CampaignId}")).StatusCode);
        }

        [Fact]
        public async Task Public_landing_by_product_works_with_api_key()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateProductCampaignAndLandingAsync(admin);

            var response = await WithApiKey().GetAsync($"/api/v1/landing/landing-by-product/{setup.ProductName}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Campaign_validation_returns_400()
        {
            var admin = await AsAdminAsync();
            var response = await admin.PostAsJsonAsync("/api/v1/campaign/addcampaign", new { name = "", isActive = true, productId = 0 });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
