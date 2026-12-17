using System.Net;
using System.Net.Http.Json;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Domain.Identities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace LandingPages.Tests
{
    /// <summary>
    /// Un Manager puede crear y editar asesores (rol Agent), y nada más.
    /// El Admin sigue pudiendo gestionar cualquier rol.
    /// </summary>
    public class ManagerUserManagementTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        private async Task<(HttpClient Admin, HttpClient Manager)> AdminAndManagerAsync()
        {
            var admin = await AsAdminAsync();
            var manager = await AsAsync(await CreateUserAsync(admin, Roles.Manager));
            return (admin, manager);
        }

        private static object NewUser(Guid roleId)
        {
            var userName = $"u-{Guid.NewGuid().ToString("N")[..8]}";
            return new { names = "Nuevo", lastNames = "Asesor", userName, email = $"{userName}@test.com", roleId };
        }

        [Fact]
        public async Task Manager_can_create_an_agent_that_can_log_in()
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var agentRole = await RoleIdAsync(admin, Roles.Agent);

            var response = await manager.PostAsJsonAsync("/api/v1/user/registeruser", NewUser(agentRole));

            AssertStatus(HttpStatusCode.OK, response);
            var body = await ReadAsync(response);
            var login = await LoginAsync(body["userName"]!.GetValue<string>(), body["temporaryPassword"]!.GetValue<string>());
            Assert.Contains(login["roles"]!.AsArray(), r => r!["name"]!.GetValue<string>() == Roles.Agent);
        }

        [Theory]
        [InlineData(Roles.Admin)]
        [InlineData(Roles.Manager)]
        [InlineData(Roles.Designer)]
        public async Task Manager_cannot_create_other_roles(string role)
        {
            var (admin, manager) = await AdminAndManagerAsync();

            var response = await manager.PostAsJsonAsync("/api/v1/user/registeruser", NewUser(await RoleIdAsync(admin, role)));

            AssertStatus(HttpStatusCode.Forbidden, response);
        }

        [Fact]
        public async Task Manager_can_update_an_agent_and_assign_campaigns()
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var productId = await CreateProductAsync(admin);
            var campaignId = await CreateCampaignAsync(admin, productId);
            var agent = await CreateUserAsync(admin, Roles.Agent);

            AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(manager, agent, campaignIds: [campaignId]));
            AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(manager, agent, isActive: false));
        }

        [Theory]
        [InlineData(Roles.Admin)]
        [InlineData(Roles.Manager)]
        [InlineData(Roles.Designer)]
        public async Task Manager_cannot_promote_an_agent(string role)
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var agent = await CreateUserAsync(admin, Roles.Agent);

            var response = await UpdateUserAsync(manager, agent, roleId: await RoleIdAsync(admin, role));

            AssertStatus(HttpStatusCode.Forbidden, response);
        }

        [Theory]
        [InlineData(Roles.Admin)]
        [InlineData(Roles.Manager)]
        [InlineData(Roles.Designer)]
        public async Task Manager_cannot_update_users_that_are_not_agents(string role)
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var target = await CreateUserAsync(admin, role);

            // Aunque deje el mismo rol, no puede tocar a un usuario que no es Agent.
            var response = await UpdateUserAsync(manager, target, email: $"{Unique("otro")}@test.com");

            AssertStatus(HttpStatusCode.Forbidden, response);
        }

        [Fact]
        public async Task Manager_cannot_downgrade_a_designer_into_an_agent()
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var designer = await CreateUserAsync(admin, Roles.Designer);

            var response = await UpdateUserAsync(manager, designer, roleId: await RoleIdAsync(admin, Roles.Agent));

            AssertStatus(HttpStatusCode.Forbidden, response);
        }

        [Fact]
        public async Task Admin_can_still_create_any_role()
        {
            var admin = await AsAdminAsync();
            foreach (var role in Roles.All)
                AssertStatus(HttpStatusCode.OK, await admin.PostAsJsonAsync("/api/v1/user/registeruser", NewUser(await RoleIdAsync(admin, role))));
        }

        [Fact]
        public async Task Register_can_assign_campaigns_in_the_same_call()
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var campaignId = await CreateCampaignAsync(admin, await CreateProductAsync(admin));
            var userName = Unique("agente");

            var response = await manager.PostAsJsonAsync("/api/v1/user/registeruser", new
            {
                names = "Con", lastNames = "Campaña", userName, email = $"{userName}@test.com",
                roleId = await RoleIdAsync(admin, Roles.Agent), campaignIds = new[] { campaignId }
            });

            AssertStatus(HttpStatusCode.OK, response);
            var users = await ReadAsync(await admin.GetAsync("/api/v1/user/getallusers"));
            var created = users.AsArray().First(u => u!["userName"]!.GetValue<string>() == userName)!;
            Assert.Equal(campaignId, created["campaigns"]!.AsArray().Single()!["id"]!.GetValue<int>());
        }

        [Fact]
        public async Task Register_with_unknown_campaign_creates_nothing()
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var userName = Unique("agente");

            var response = await manager.PostAsJsonAsync("/api/v1/user/registeruser", new
            {
                names = "Sin", lastNames = "Campaña", userName, email = $"{userName}@test.com",
                roleId = await RoleIdAsync(admin, Roles.Agent), campaignIds = new[] { 999_999 }
            });

            AssertStatus(HttpStatusCode.NotFound, response);
            var users = await ReadAsync(await admin.GetAsync("/api/v1/user/getallusers"));
            Assert.DoesNotContain(users.AsArray(), u => u!["userName"]!.GetValue<string>() == userName);
        }

        [Fact]
        public async Task Manager_gets_403_before_duplicate_checks_when_creating_another_role()
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var response = await manager.PostAsJsonAsync("/api/v1/user/registeruser", new
            {
                names = "A", lastNames = "B", userName = ApiFactory.AdminUser, email = "otro@test.com",
                roleId = await RoleIdAsync(admin, Roles.Admin)
            });

            AssertStatus(HttpStatusCode.Forbidden, response);
        }

        [Theory]
        [InlineData(Roles.Designer)]
        [InlineData(Roles.Admin)]
        public async Task Manager_cannot_edit_an_agent_that_also_has_another_role(string extraRole)
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var agent = await CreateUserAsync(admin, Roles.Agent);
            using (var scope = Factory.Services.CreateScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                var entity = await users.FindByIdAsync(agent.UserId.ToString());
                Assert.True((await users.AddToRoleAsync(entity!, extraRole)).Succeeded);
            }

            AssertStatus(HttpStatusCode.Forbidden, await UpdateUserAsync(manager, agent, isActive: false));
        }

        [Fact]
        public async Task Forbidden_update_leaves_the_target_untouched()
        {
            var (admin, manager) = await AdminAndManagerAsync();
            var designer = await CreateUserAsync(admin, Roles.Designer);

            AssertStatus(HttpStatusCode.Forbidden, await UpdateUserAsync(manager, designer, isActive: false));

            // Sigue activo: puede iniciar sesión.
            await LoginAsync(designer.UserName, designer.Password);
        }
    }
}
