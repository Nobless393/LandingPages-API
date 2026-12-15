using System.Net;
using System.Net.Http.Json;
using LandingPages.Contracts.Common.Constants;

namespace LandingPages.Tests
{
    public class LeadFlowTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        [Fact]
        public async Task Lead_can_arrive_by_landing_campaign_or_product()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);

            var byLanding = await CreateLeadAsync(NewLead(landingId: setup.LandingId));
            Assert.Equal(setup.CampaignId, byLanding["campaignId"]!.GetValue<int>());

            var byCampaign = await CreateLeadAsync(NewLead(campaignId: setup.CampaignId));
            Assert.Equal(setup.CampaignId, byCampaign["campaignId"]!.GetValue<int>());
            Assert.Null(byCampaign["landingId"]);

            var byProduct = await CreateLeadAsync(NewLead(productId: setup.ProductId));
            Assert.Equal(setup.CampaignId, byProduct["campaignId"]!.GetValue<int>());
            Assert.Equal(setup.LandingId, byProduct["landingId"]!.GetValue<Guid>());
        }

        [Fact]
        public async Task Landing_wins_over_a_mismatched_campaign()
        {
            var admin = await AsAdminAsync();
            var first = await CreateSetupAsync(admin);
            var second = await CreateSetupAsync(admin);

            var lead = await CreateLeadAsync(NewLead(landingId: first.LandingId, campaignId: second.CampaignId));
            Assert.Equal(first.CampaignId, lead["campaignId"]!.GetValue<int>());
        }

        [Fact]
        public async Task Unknown_landing_or_campaign_returns_400()
        {
            AssertStatus(HttpStatusCode.BadRequest, await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(landingId: Guid.NewGuid())));
            AssertStatus(HttpStatusCode.BadRequest, await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead(campaignId: 999_999)));
            AssertStatus(HttpStatusCode.BadRequest, await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", NewLead()));
        }

        [Fact]
        public async Task Advisors_are_notified_only_if_active_and_in_the_campaign()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var other = await CreateSetupAsync(admin);
            var active = await CreateUserAsync(admin, Roles.Agent, setup.CampaignId);
            var inactive = await CreateUserAsync(admin, Roles.Agent, setup.CampaignId);
            var otherCampaign = await CreateUserAsync(admin, Roles.Agent, other.CampaignId);
            AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(admin, inactive, isActive: false, campaignIds: [setup.CampaignId]));

            Factory.Emails.Sent.Clear();
            await CreateLeadAsync(NewLead(landingId: setup.LandingId, json: "{\"nombre\":\"<script>alert(1)</script>\",\"telefono\":\"600\"}"));

            var email = Assert.Single(Factory.Emails.Sent);
            Assert.Equal([active.Email], email.To);
            Assert.Contains(setup.CampaignName, email.Subject);
            // Los datos del formulario llegan escapados: no se puede inyectar HTML en el correo.
            Assert.DoesNotContain("<script>", email.HtmlBody);
            Assert.Contains("&lt;script&gt;", email.HtmlBody);
            Assert.DoesNotContain(otherCampaign.Email, email.To);
        }

        [Fact]
        public async Task No_email_when_campaign_has_no_advisors_but_lead_is_saved()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);

            Factory.Emails.Sent.Clear();
            var lead = await CreateLeadAsync(NewLead(landingId: setup.LandingId));

            Assert.Empty(Factory.Emails.Sent);
            AssertStatus(HttpStatusCode.OK, await admin.GetAsync($"/api/v1/lead/{lead["leadId"]!.GetValue<Guid>()}"));
        }

        [Fact]
        public async Task Supervisor_sees_all_and_unassigned_leads()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var leadId = (await CreateLeadAsync(NewLead(landingId: setup.LandingId)))["leadId"]!.GetValue<Guid>();

            var all = await ReadAsync(await admin.GetAsync("/api/v1/lead/getleads"));
            Assert.Contains(all.AsArray(), l => l!["leadId"]!.GetValue<Guid>() == leadId);

            var unassigned = await ReadAsync(await admin.GetAsync("/api/v1/lead/unassignedLeads"));
            Assert.Contains(unassigned.AsArray(), l => l!["leadId"]!.GetValue<Guid>() == leadId);
        }

        [Fact]
        public async Task Full_lead_management_flow()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var agent = await CreateUserAsync(admin, Roles.Agent, setup.CampaignId);
            var agentClient = await AsAsync(agent);
            var leadId = (await CreateLeadAsync(NewLead(landingId: setup.LandingId)))["leadId"]!.GetValue<Guid>();

            // 1. El asesor ve el lead entre los sin asignar de SU campaña.
            var pool = await ReadAsync(await agentClient.GetAsync($"/api/v1/lead/unassignedLeadsById/{agent.UserId}"));
            Assert.Contains(pool.AsArray(), l => l!["leadId"]!.GetValue<Guid>() == leadId);

            // 2. El manager se lo asigna.
            AssertStatus(HttpStatusCode.OK, await admin.PutAsJsonAsync("/api/v1/lead/assign-user", new { leadId, userId = agent.UserId }));

            // 3. Ahora aparece en "mis leads" y ya no entre los sin asignar.
            var mine = await ReadAsync(await agentClient.GetAsync($"/api/v1/lead/assigned/{agent.UserId}"));
            Assert.Contains(mine.AsArray(), l => l!["leadId"]!.GetValue<Guid>() == leadId);
            var poolAfter = await ReadAsync(await agentClient.GetAsync($"/api/v1/lead/unassignedLeadsById/{agent.UserId}"));
            Assert.DoesNotContain(poolAfter.AsArray(), l => l!["leadId"]!.GetValue<Guid>() == leadId);

            // 4. Lo gestiona: Nuevo -> Seguimiento -> Propuesta -> Negociación -> Ganado
            foreach (var status in new[] { 2, 4, 5, 6 })
            {
                AssertStatus(HttpStatusCode.Created, await agentClient.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                    new { leadId, managementLeadId = status, description = $"Paso a {status}" }));
            }

            // 5. Cerrado: ya no se puede cambiar.
            AssertStatus(HttpStatusCode.BadRequest, await agentClient.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                new { leadId, managementLeadId = 8, description = "no" }));

            // 6. Historial completo, del más reciente al más antiguo.
            var history = await ReadAsync(await agentClient.GetAsync($"/api/v1/leadstatushistory/{leadId}"));
            Assert.Equal([6, 5, 4, 2, 1], history.AsArray().Select(h => h!["managementLeadId"]!.GetValue<int>()));

            var lead = await ReadAsync(await agentClient.GetAsync($"/api/v1/lead/{leadId}"));
            Assert.Equal(6, lead["mangementLeadId"]!.GetValue<int>());
        }

        [Fact]
        public async Task Status_errors()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var leadId = (await CreateLeadAsync(NewLead(landingId: setup.LandingId)))["leadId"]!.GetValue<Guid>();

            AssertStatus(HttpStatusCode.NotFound, await admin.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                new { leadId, managementLeadId = 99, description = "x" }));
            AssertStatus(HttpStatusCode.NotFound, await admin.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                new { leadId = Guid.NewGuid(), managementLeadId = 2, description = "x" }));
            AssertStatus(HttpStatusCode.BadRequest, await admin.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                new { leadId, managementLeadId = 0, description = "x" }));
            AssertStatus(HttpStatusCode.NotFound, await admin.GetAsync($"/api/v1/leadstatushistory/{Guid.NewGuid()}"));
        }

        [Fact]
        public async Task Agent_cannot_manage_or_read_history_of_other_leads()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var owner = await CreateUserAsync(admin, Roles.Agent, setup.CampaignId);
            var intruder = await AsAsync(await CreateUserAsync(admin, Roles.Agent, setup.CampaignId));
            var leadId = (await CreateLeadAsync(NewLead(landingId: setup.LandingId)))["leadId"]!.GetValue<Guid>();
            AssertStatus(HttpStatusCode.OK, await admin.PutAsJsonAsync("/api/v1/lead/assign-user", new { leadId, userId = owner.UserId }));

            AssertStatus(HttpStatusCode.Forbidden, await intruder.GetAsync($"/api/v1/leadstatushistory/{leadId}"));
            AssertStatus(HttpStatusCode.Forbidden, await intruder.PostAsJsonAsync("/api/v1/leadstatushistory/handlingLead",
                new { leadId, managementLeadId = 2, description = "intento" }));
            AssertStatus(HttpStatusCode.Forbidden, await intruder.GetAsync($"/api/v1/lead/unassignedLeadsById/{owner.UserId}"));
        }

        [Fact]
        public async Task Assign_user_validations()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var other = await CreateSetupAsync(admin);
            var outsider = await CreateUserAsync(admin, Roles.Agent, other.CampaignId);
            var inactive = await CreateUserAsync(admin, Roles.Agent, setup.CampaignId);
            AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(admin, inactive, isActive: false, campaignIds: [setup.CampaignId]));
            var leadId = (await CreateLeadAsync(NewLead(landingId: setup.LandingId)))["leadId"]!.GetValue<Guid>();

            AssertStatus(HttpStatusCode.BadRequest, await admin.PutAsJsonAsync("/api/v1/lead/assign-user", new { leadId, userId = outsider.UserId }));
            AssertStatus(HttpStatusCode.BadRequest, await admin.PutAsJsonAsync("/api/v1/lead/assign-user", new { leadId, userId = inactive.UserId }));
            AssertStatus(HttpStatusCode.BadRequest, await admin.PutAsJsonAsync("/api/v1/lead/assign-user", new { leadId, userId = Guid.NewGuid() }));
            AssertStatus(HttpStatusCode.NotFound, await admin.PutAsJsonAsync("/api/v1/lead/assign-user", new { leadId = Guid.NewGuid(), userId = outsider.UserId }));
        }

        [Fact]
        public async Task Supervisor_edit_applies_state_rules_and_records_history()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var leadId = (await CreateLeadAsync(NewLead(landingId: setup.LandingId)))["leadId"]!.GetValue<Guid>();

            object Edit(int status, string json = "{\"nombre\":\"Ana Editada\"}") => new
            {
                landingId = setup.LandingId,
                campaignId = setup.CampaignId,
                assignedTo = (Guid?)null,
                managementLeadId = status,
                responseDataJson = json,
                productId = setup.ProductId,
                hasAcceptedTerms = true
            };

            var edited = await admin.PutAsJsonAsync($"/api/v1/lead/updatestatus?leadId={leadId}", Edit(2));
            AssertStatus(HttpStatusCode.OK, edited);
            Assert.Contains("Ana Editada", (await ReadAsync(edited))["responseDataJson"]!.GetValue<string>());

            AssertStatus(HttpStatusCode.BadRequest, await admin.PutAsJsonAsync($"/api/v1/lead/updatestatus?leadId={leadId}", Edit(1)));
            AssertStatus(HttpStatusCode.BadRequest, await admin.PutAsJsonAsync($"/api/v1/lead/updatestatus?leadId={leadId}", Edit(3, "roto")));
            AssertStatus(HttpStatusCode.NotFound, await admin.PutAsJsonAsync($"/api/v1/lead/updatestatus?leadId={Guid.NewGuid()}", Edit(2)));

            var history = await ReadAsync(await admin.GetAsync($"/api/v1/leadstatushistory/{leadId}"));
            Assert.Equal([2, 1], history.AsArray().Select(h => h!["managementLeadId"]!.GetValue<int>()));

            var agent = await AsAsync(await CreateUserAsync(admin, Roles.Agent, setup.CampaignId));
            AssertStatus(HttpStatusCode.Forbidden, await agent.PutAsJsonAsync($"/api/v1/lead/updatestatus?leadId={leadId}", Edit(3)));
        }

        [Fact]
        public async Task Agent_without_campaigns_gets_empty_lists()
        {
            var admin = await AsAdminAsync();
            var agent = await CreateUserAsync(admin, Roles.Agent);
            var client = await AsAsync(agent);

            Assert.Empty((await ReadAsync(await client.GetAsync($"/api/v1/lead/assigned/{agent.UserId}"))).AsArray());
            Assert.Empty((await ReadAsync(await client.GetAsync($"/api/v1/lead/unassignedLeadsById/{agent.UserId}"))).AsArray());
            Assert.Empty((await ReadAsync(await client.GetAsync($"/api/v1/landing/landingsbyuserId/{agent.UserId}"))).AsArray());
        }
    }
}
