using System.Net;
using LandingPages.Contracts.Common.Constants;

namespace LandingPages.Tests
{
    /// <summary>
    /// El sistema nunca se queda sin un Admin activo. Clase propia (base de datos propia)
    /// porque las pruebas dependen de cuántos Admins existen.
    /// </summary>
    public class LastAdminTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        [Fact]
        public async Task The_last_active_admin_cannot_be_deactivated_or_demoted()
        {
            var admin = await AsAdminAsync();
            var adminRole = await RoleIdAsync(admin, Roles.Admin);
            var seed = await SeedAdminAsync(admin, adminRole);

            // Único Admin: no puede desactivarse ni quitarse el rol.
            var deactivate = await UpdateUserAsync(admin, seed, isActive: false);
            AssertStatus(HttpStatusCode.Conflict, deactivate);
            Assert.Contains("administrador activo", await deactivate.Content.ReadAsStringAsync());
            AssertStatus(HttpStatusCode.Conflict, await UpdateUserAsync(admin, seed, roleId: await RoleIdAsync(admin, Roles.Manager)));

            // Sigue pudiendo entrar.
            await LoginAsync(ApiFactory.AdminUser, ApiFactory.AdminPassword);

            // Con otro Admin activo, ya se puede desactivar o degradar a uno de los dos.
            var second = await CreateUserAsync(admin, Roles.Admin);
            AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(admin, second, roleId: await RoleIdAsync(admin, Roles.Manager)));

            // Al degradar al segundo, el primero vuelve a ser el único: de nuevo protegido.
            AssertStatus(HttpStatusCode.Conflict, await UpdateUserAsync(admin, seed, isActive: false));
        }

        [Fact]
        public async Task An_inactive_admin_does_not_count_as_a_backup()
        {
            var admin = await AsAdminAsync();
            var adminRole = await RoleIdAsync(admin, Roles.Admin);
            var inactive = await CreateUserAsync(admin, Roles.Admin);
            AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(admin, inactive, isActive: false));

            var seed = await SeedAdminAsync(admin, adminRole);

            AssertStatus(HttpStatusCode.Conflict, await UpdateUserAsync(admin, seed, isActive: false));
        }

        private async Task<TestUser> SeedAdminAsync(HttpClient admin, Guid adminRole)
        {
            var users = await ReadAsync(await admin.GetAsync("/api/v1/user/getallusers"));
            var u = users.AsArray().First(x => x!["userName"]!.GetValue<string>() == ApiFactory.AdminUser)!;
            return new TestUser(u["userId"]!.GetValue<Guid>(), ApiFactory.AdminUser, ApiFactory.AdminPassword, u["email"]!.GetValue<string>(), adminRole);
        }
    }
}
