using System.Net;
using System.Net.Http.Json;
using LandingPages.Contracts.Common.Constants;

namespace LandingPages.Tests
{
    public class AuthAndUserFlowTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        [Fact]
        public async Task Login_returns_tokens_roles_and_expiry_in_seconds()
        {
            var body = await LoginAsync(ApiFactory.AdminUser, ApiFactory.AdminPassword);

            Assert.False(string.IsNullOrEmpty(body["accessToken"]!.GetValue<string>()));
            Assert.False(string.IsNullOrEmpty(body["refreshToken"]!.GetValue<string>()));
            Assert.Equal(3600, body["expiresIn"]!.GetValue<long>());
            Assert.Contains(body["roles"]!.AsArray(), r => r!["name"]?.GetValue<string>() == Roles.Admin || r!.ToJsonString().Contains(Roles.Admin));
        }

        [Fact]
        public async Task Empty_credentials_return_401()
        {
            var response = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = "", password = "" });
            AssertStatus(HttpStatusCode.Unauthorized, response);
        }

        [Fact]
        public async Task Inactive_user_cannot_log_in()
        {
            var admin = await AsAdminAsync();
            var user = await CreateUserAsync(admin, Roles.Agent);
            AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(admin, user, isActive: false));

            var login = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = user.UserName, password = user.Password });
            AssertStatus(HttpStatusCode.Unauthorized, login);
        }

        [Fact]
        public async Task Successful_login_resets_failed_attempts()
        {
            var admin = await AsAdminAsync();
            var user = await CreateUserAsync(admin, Roles.Agent);

            for (var i = 0; i < 4; i++)
                await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = user.UserName, password = "mala" });

            await LoginAsync(user.UserName, user.Password); // resetea el contador

            for (var i = 0; i < 4; i++)
                await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = user.UserName, password = "mala" });

            await LoginAsync(user.UserName, user.Password); // sigue sin bloquearse
        }

        [Fact]
        public async Task Refresh_with_invalid_tokens_returns_401()
        {
            var login = await LoginAsync(ApiFactory.AdminUser, ApiFactory.AdminPassword);

            var wrongRefresh = await Anonymous().PostAsJsonAsync("/api/v1/auth/refresh",
                new { accessToken = login["accessToken"]!.GetValue<string>(), refreshToken = "no-es-valido" });
            AssertStatus(HttpStatusCode.Unauthorized, wrongRefresh);

            var garbageAccess = await Anonymous().PostAsJsonAsync("/api/v1/auth/refresh",
                new { accessToken = "basura", refreshToken = login["refreshToken"]!.GetValue<string>() });
            AssertStatus(HttpStatusCode.Unauthorized, garbageAccess);
        }

        [Fact]
        public async Task Refreshed_access_token_works()
        {
            var login = await LoginAsync(ApiFactory.AdminUser, ApiFactory.AdminPassword);
            var refreshed = await ReadAsync(await Anonymous().PostAsJsonAsync("/api/v1/auth/refresh", new
            {
                accessToken = login["accessToken"]!.GetValue<string>(),
                refreshToken = login["refreshToken"]!.GetValue<string>()
            }));

            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new("Bearer", refreshed["accessToken"]!.GetValue<string>());
            AssertStatus(HttpStatusCode.OK, await client.GetAsync("/api/v1/user/getallusers"));
        }

        [Fact]
        public async Task Tampered_or_missing_token_is_rejected()
        {
            var login = await LoginAsync(ApiFactory.AdminUser, ApiFactory.AdminPassword);
            var token = login["accessToken"]!.GetValue<string>();

            var tampered = Factory.CreateClient();
            tampered.DefaultRequestHeaders.Authorization = new("Bearer", token[..^4] + "AAAA");
            AssertStatus(HttpStatusCode.Unauthorized, await tampered.GetAsync("/api/v1/user/getallusers"));

            AssertStatus(HttpStatusCode.Unauthorized, await Anonymous().GetAsync("/api/v1/user/getallusers"));
        }

        [Fact]
        public async Task Change_password_validations()
        {
            var admin = await AsAdminAsync();
            var user = await CreateUserAsync(admin, Roles.Agent);
            var client = await AsAsync(user);

            AssertStatus(HttpStatusCode.Unauthorized, await Anonymous().PostAsJsonAsync("/api/v1/auth/change-password",
                new { currentPassword = "x", newPassword = "Nueva-Clave-123!" }));

            AssertStatus(HttpStatusCode.BadRequest, await client.PostAsJsonAsync("/api/v1/auth/change-password",
                new { currentPassword = "incorrecta", newPassword = "Nueva-Clave-123!" }));

            AssertStatus(HttpStatusCode.BadRequest, await client.PostAsJsonAsync("/api/v1/auth/change-password",
                new { currentPassword = user.Password, newPassword = "corta" }));

            // La contraseña antigua deja de servir tras cambiarla.
            AssertStatus(HttpStatusCode.NoContent, await client.PostAsJsonAsync("/api/v1/auth/change-password",
                new { currentPassword = user.Password, newPassword = "Nueva-Clave-123!" }));
            AssertStatus(HttpStatusCode.Unauthorized, await Anonymous().PostAsJsonAsync("/api/v1/auth/login",
                new { userName = user.UserName, password = user.Password }));
        }

        [Fact]
        public async Task Register_rejects_duplicates_and_unknown_role()
        {
            var admin = await AsAdminAsync();
            var user = await CreateUserAsync(admin, Roles.Agent);

            var sameUserName = await admin.PostAsJsonAsync("/api/v1/user/registeruser",
                new { names = "A", lastNames = "B", userName = user.UserName.ToUpper(), email = "otro@test.com", roleId = user.RoleId });
            AssertStatus(HttpStatusCode.Conflict, sameUserName);

            var sameEmail = await admin.PostAsJsonAsync("/api/v1/user/registeruser",
                new { names = "A", lastNames = "B", userName = Unique("nuevo"), email = user.Email.ToUpper(), roleId = user.RoleId });
            AssertStatus(HttpStatusCode.Conflict, sameEmail);

            var badRole = await admin.PostAsJsonAsync("/api/v1/user/registeruser",
                new { names = "A", lastNames = "B", userName = Unique("nuevo"), email = $"{Unique("x")}@test.com", roleId = Guid.NewGuid() });
            AssertStatus(HttpStatusCode.NotFound, badRole);
        }

        [Fact]
        public async Task Update_user_renames_and_changes_role_and_campaigns()
        {
            var admin = await AsAdminAsync();
            var productId = await CreateProductAsync(admin);
            var campaignA = await CreateCampaignAsync(admin, productId);
            var campaignB = await CreateCampaignAsync(admin, productId);
            var user = await CreateUserAsync(admin, Roles.Agent, campaignA);

            var newName = Unique("renombrado");
            var managerRole = await RoleIdAsync(admin, Roles.Manager);
            var update = await UpdateUserAsync(admin, user, userName: newName, roleId: managerRole, campaignIds: [campaignB]);
            AssertStatus(HttpStatusCode.OK, update);
            var body = await ReadAsync(update);
            Assert.Equal([campaignB], body["newlyAssignedCampaigns"]!.AsArray().Select(n => n!.GetValue<int>()));

            // Entra con el nombre nuevo y ya tiene permisos de Manager.
            var renamed = await AsUserAsync(newName, user.Password);
            AssertStatus(HttpStatusCode.OK, await renamed.GetAsync("/api/v1/lead/getleads"));

            var users = await ReadAsync(await admin.GetAsync("/api/v1/user/getallusers"));
            var stored = users.AsArray().First(u => u!["userId"]!.GetValue<Guid>() == user.UserId)!;
            Assert.Equal(newName, stored["userName"]!.GetValue<string>());
            Assert.Equal([campaignB], stored["campaigns"]!.AsArray().Select(c => c!["id"]!.GetValue<int>()));
        }

        [Fact]
        public async Task Update_user_rejects_duplicates_and_unknown_data()
        {
            var admin = await AsAdminAsync();
            var first = await CreateUserAsync(admin, Roles.Agent);
            var second = await CreateUserAsync(admin, Roles.Agent);

            AssertStatus(HttpStatusCode.Conflict, await UpdateUserAsync(admin, second, userName: first.UserName));
            AssertStatus(HttpStatusCode.Conflict, await UpdateUserAsync(admin, second, email: first.Email));
            AssertStatus(HttpStatusCode.NotFound, await UpdateUserAsync(admin, second, campaignIds: [999_999]));
            AssertStatus(HttpStatusCode.NotFound, await UpdateUserAsync(admin, second, roleId: Guid.NewGuid()));
            AssertStatus(HttpStatusCode.NotFound, await UpdateUserAsync(admin, second with { UserId = Guid.NewGuid() }));
        }

        [Theory]
        [InlineData(Roles.Agent)]
        [InlineData(Roles.Designer)]
        [InlineData(Roles.Manager)]
        public async Task Users_cannot_create_their_own_role_or_promote_to_admin(string role)
        {
            var admin = await AsAdminAsync();
            var user = await CreateUserAsync(admin, role);
            var client = await AsAsync(user);

            AssertStatus(HttpStatusCode.Forbidden, await client.PostAsJsonAsync("/api/v1/user/registeruser",
                new { names = "A", lastNames = "B", userName = Unique("x"), email = $"{Unique("x")}@test.com", roleId = user.RoleId }));
            AssertStatus(HttpStatusCode.Forbidden, await UpdateUserAsync(client, user, roleId: await RoleIdAsync(admin, Roles.Admin)));
        }

        [Fact]
        public async Task Users_and_roles_lists_are_for_admin_and_manager()
        {
            var admin = await AsAdminAsync();
            var manager = await AsAsync(await CreateUserAsync(admin, Roles.Manager));
            var agent = await AsAsync(await CreateUserAsync(admin, Roles.Agent));

            AssertStatus(HttpStatusCode.OK, await manager.GetAsync("/api/v1/user/getallusers"));
            AssertStatus(HttpStatusCode.OK, await manager.GetAsync("/api/v1/role/getroles"));
            AssertStatus(HttpStatusCode.Forbidden, await agent.GetAsync("/api/v1/user/getallusers"));
            AssertStatus(HttpStatusCode.Forbidden, await agent.GetAsync("/api/v1/role/getroles"));

            var roles = await ReadAsync(await admin.GetAsync("/api/v1/role/getroles"));
            Assert.Equal(Roles.All.OrderBy(r => r), roles.AsArray().Select(r => r!["normalizedName"]!.GetValue<string>()).OrderBy(r => r));
        }
    }
}
