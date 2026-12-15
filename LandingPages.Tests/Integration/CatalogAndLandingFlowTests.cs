using System.Net;
using System.Net.Http.Json;
using LandingPages.Contracts.Common.Constants;

namespace LandingPages.Tests
{
    public class CatalogAndLandingFlowTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        // ---------- Productos ----------

        [Fact]
        public async Task Product_create_list_get_and_duplicates()
        {
            var admin = await AsAdminAsync();
            var name = Unique("Producto");
            var id = await CreateProductAsync(admin, name);

            AssertStatus(HttpStatusCode.Conflict, await admin.PostAsJsonAsync("/api/v1/product/", new { name = name.ToUpper() }));
            AssertStatus(HttpStatusCode.BadRequest, await admin.PostAsJsonAsync("/api/v1/product/", new { name = "" }));

            // La landing pública puede leer los productos con la API key.
            var list = await ReadAsync(await WithApiKey().GetAsync("/api/v1/product/getproducts"));
            Assert.Contains(list.AsArray(), p => p!["id"]!.GetValue<int>() == id);

            var one = await ReadAsync(await WithApiKey().GetAsync($"/api/v1/product/{id}"));
            Assert.Equal(name, one["name"]!.GetValue<string>());

            AssertStatus(HttpStatusCode.NotFound, await admin.GetAsync("/api/v1/product/999999"));
            AssertStatus(HttpStatusCode.Unauthorized, await WithApiKey().PostAsJsonAsync("/api/v1/product/", new { name = Unique("x") }));
        }

        // ---------- Campañas ----------

        [Fact]
        public async Task Campaign_full_lifecycle()
        {
            var admin = await AsAdminAsync();
            var productA = await CreateProductAsync(admin);
            var productB = await CreateProductAsync(admin);
            var name = Unique("Campaña");
            var id = await CreateCampaignAsync(admin, productA, name);

            var byId = await ReadAsync(await admin.GetAsync($"/api/v1/campaign/{id}"));
            Assert.Equal(name, byId["name"]!.GetValue<string>());
            Assert.Equal(productA, byId["product"]!["id"]!.GetValue<int>());

            var update = await admin.PutAsJsonAsync($"/api/v1/campaign/{id}", new { name = name + "-v2", isActive = false, productId = productB });
            AssertStatus(HttpStatusCode.OK, update);

            var list = await ReadAsync(await admin.GetAsync("/api/v1/campaign/getcampaigns"));
            var stored = list.AsArray().First(c => c!["id"]!.GetValue<int>() == id)!;
            Assert.Equal(name + "-v2", stored["name"]!.GetValue<string>());
            Assert.False(stored["isActive"]!.GetValue<bool>());
            Assert.Equal(productB, stored["product"]!["id"]!.GetValue<int>());

            AssertStatus(HttpStatusCode.NoContent, await admin.DeleteAsync($"/api/v1/campaign/{id}"));
            AssertStatus(HttpStatusCode.NotFound, await admin.GetAsync($"/api/v1/campaign/{id}"));
            AssertStatus(HttpStatusCode.NotFound, await admin.DeleteAsync($"/api/v1/campaign/{id}"));
        }

        [Fact]
        public async Task Campaign_errors()
        {
            var admin = await AsAdminAsync();
            var productId = await CreateProductAsync(admin);
            var name = Unique("Campaña");
            var id = await CreateCampaignAsync(admin, productId, name);
            var other = await CreateCampaignAsync(admin, productId);

            AssertStatus(HttpStatusCode.Conflict, await admin.PostAsJsonAsync("/api/v1/campaign/addcampaign", new { name = name.ToLower(), isActive = true, productId }));
            AssertStatus(HttpStatusCode.NotFound, await admin.PostAsJsonAsync("/api/v1/campaign/addcampaign", new { name = Unique("c"), isActive = true, productId = 999_999 }));
            AssertStatus(HttpStatusCode.Conflict, await admin.PutAsJsonAsync($"/api/v1/campaign/{other}", new { name, isActive = true, productId }));
            AssertStatus(HttpStatusCode.NotFound, await admin.PutAsJsonAsync("/api/v1/campaign/999999", new { name = Unique("c"), isActive = true, productId }));
            AssertStatus(HttpStatusCode.NotFound, await admin.PutAsJsonAsync($"/api/v1/campaign/{id}", new { name = Unique("c"), isActive = true, productId = 999_999 }));
        }

        [Theory]
        [InlineData(Roles.Designer, HttpStatusCode.Created)]
        [InlineData(Roles.Manager, HttpStatusCode.Created)]
        [InlineData(Roles.Agent, HttpStatusCode.Forbidden)]
        public async Task Who_can_create_campaigns(string role, HttpStatusCode expected)
        {
            var admin = await AsAdminAsync();
            var productId = await CreateProductAsync(admin);
            var client = await AsAsync(await CreateUserAsync(admin, role));

            AssertStatus(expected, await client.PostAsJsonAsync("/api/v1/campaign/addcampaign", new { name = Unique("c"), isActive = true, productId }));
        }

        [Fact]
        public async Task Campaigns_by_user_respects_assignment()
        {
            var admin = await AsAdminAsync();
            var productId = await CreateProductAsync(admin);
            var mine = await CreateCampaignAsync(admin, productId);
            var notMine = await CreateCampaignAsync(admin, productId);
            var agent = await CreateUserAsync(admin, Roles.Agent, mine);
            var otherAgent = await CreateUserAsync(admin, Roles.Agent);
            var client = await AsAsync(agent);

            var campaigns = await ReadAsync(await client.GetAsync($"/api/v1/campaign/by-user/{agent.UserId}"));
            var ids = campaigns.AsArray().Select(c => c!["id"]!.GetValue<int>()).ToList();
            Assert.Contains(mine, ids);
            Assert.DoesNotContain(notMine, ids);

            AssertStatus(HttpStatusCode.Forbidden, await client.GetAsync($"/api/v1/campaign/by-user/{otherAgent.UserId}"));

            // Sin campañas: lista vacía, no error.
            var empty = await ReadAsync(await (await AsAsync(otherAgent)).GetAsync($"/api/v1/campaign/by-user/{otherAgent.UserId}"));
            Assert.Empty(empty.AsArray());
        }

        // ---------- Landings ----------

        [Fact]
        public async Task Landing_with_image_is_served_and_replaced_on_update()
        {
            var admin = await AsAdminAsync();
            var productId = await CreateProductAsync(admin);
            var campaignId = await CreateCampaignAsync(admin, productId);
            var name = Unique("landing");

            using var form = LandingForm(name, campaignId, PngBytes());
            var created = await admin.PostAsync("/api/v1/landing/addlanding", form);
            AssertStatus(HttpStatusCode.Created, created);
            var body = await ReadAsync(created);
            var landingId = body["landingId"]!.GetValue<Guid>();
            var firstImage = body["image"]!.GetValue<string>();
            Assert.StartsWith("/Files/", firstImage);
            Assert.False(body["isVisbile"]!.GetValue<bool>()); // se crea oculta

            var image = await Anonymous().GetAsync(firstImage);
            AssertStatus(HttpStatusCode.OK, image);
            Assert.Equal("nosniff", image.Headers.GetValues("X-Content-Type-Options").Single());

            using var updateForm = LandingForm(name, campaignId, PngBytes(80, 80));
            var updated = await ReadAsync(await admin.PutAsync($"/api/v1/landing/{landingId}", updateForm));
            var secondImage = updated["image"]!.GetValue<string>();
            Assert.NotEqual(firstImage, secondImage);

            AssertStatus(HttpStatusCode.NotFound, await Anonymous().GetAsync(firstImage)); // la antigua se borró
            AssertStatus(HttpStatusCode.OK, await Anonymous().GetAsync(secondImage));

            // Actualizar sin imagen conserva la actual.
            using var noImageForm = LandingForm(name, campaignId);
            var kept = await ReadAsync(await admin.PutAsync($"/api/v1/landing/{landingId}", noImageForm));
            Assert.Equal(secondImage, kept["image"]!.GetValue<string>());

            // Borrar la landing borra también su imagen.
            AssertStatus(HttpStatusCode.NoContent, await admin.DeleteAsync($"/api/v1/landing/{landingId}"));
            AssertStatus(HttpStatusCode.NotFound, await Anonymous().GetAsync(secondImage));
        }

        [Fact]
        public async Task Landing_validation_errors()
        {
            var admin = await AsAdminAsync();
            var productId = await CreateProductAsync(admin);
            var campaignId = await CreateCampaignAsync(admin, productId);
            var existing = Unique("landing");
            await CreateLandingAsync(admin, campaignId, existing);

            using (var f = LandingForm(existing.ToUpper(), campaignId)) AssertStatus(HttpStatusCode.Conflict, await admin.PostAsync("/api/v1/landing/addlanding", f));
            using (var f = LandingForm(Unique("l"), 999_999)) AssertStatus(HttpStatusCode.NotFound, await admin.PostAsync("/api/v1/landing/addlanding", f));
            using (var f = LandingForm(Unique("l"), campaignId, formJson: "no-json")) AssertStatus(HttpStatusCode.BadRequest, await admin.PostAsync("/api/v1/landing/addlanding", f));
            using (var f = LandingForm(Unique("l"), campaignId, "<html>no soy imagen</html>"u8.ToArray())) AssertStatus(HttpStatusCode.BadRequest, await admin.PostAsync("/api/v1/landing/addlanding", f));
            using (var f = LandingForm(Unique("l"), campaignId, PngBytes(), "virus.exe")) AssertStatus(HttpStatusCode.BadRequest, await admin.PostAsync("/api/v1/landing/addlanding", f));
            using (var f = LandingForm(Unique("l"), campaignId)) AssertStatus(HttpStatusCode.NotFound, await admin.PutAsync($"/api/v1/landing/{Guid.NewGuid()}", f));
        }

        [Fact]
        public async Task Landing_reads_by_id_and_list()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);

            var byKey = await ReadAsync(await WithApiKey().GetAsync($"/api/v1/landing/{setup.LandingId}"));
            Assert.Equal(setup.LandingName, byKey["templateName"]!.GetValue<string>());
            Assert.Equal(setup.CampaignName, byKey["campaign"]!["name"]!.GetValue<string>());

            AssertStatus(HttpStatusCode.NotFound, await WithApiKey().GetAsync($"/api/v1/landing/{Guid.NewGuid()}"));
            AssertStatus(HttpStatusCode.Unauthorized, await Anonymous().GetAsync($"/api/v1/landing/{setup.LandingId}"));

            var list = await ReadAsync(await admin.GetAsync("/api/v1/landing/getlandings"));
            Assert.Contains(list.AsArray(), l => l!["id"]!.GetValue<Guid>() == setup.LandingId);
            AssertStatus(HttpStatusCode.Unauthorized, await WithApiKey().GetAsync("/api/v1/landing/getlandings"));
        }

        [Fact]
        public async Task Landing_by_product_only_returns_visible_landing_of_active_campaign()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var url = $"/api/v1/landing/landing-by-product/{setup.ProductName}";

            AssertStatus(HttpStatusCode.OK, await WithApiKey().GetAsync(url));
            AssertStatus(HttpStatusCode.OK, await WithApiKey().GetAsync(url.ToUpper().Replace("/API/V1/LANDING/LANDING-BY-PRODUCT/", "/api/v1/landing/landing-by-product/")));

            // Oculta -> no se encuentra
            AssertStatus(HttpStatusCode.OK, await admin.PutAsJsonAsync($"/api/v1/landingPW/{setup.LandingId}", new { isVisible = false }));
            AssertStatus(HttpStatusCode.NotFound, await WithApiKey().GetAsync(url));

            // Visible otra vez pero con la campaña desactivada -> tampoco
            AssertStatus(HttpStatusCode.OK, await admin.PutAsJsonAsync($"/api/v1/landingPW/{setup.LandingId}", new { isVisible = true }));
            AssertStatus(HttpStatusCode.OK, await admin.PutAsJsonAsync($"/api/v1/campaign/{setup.CampaignId}", new { name = setup.CampaignName, isActive = false, productId = setup.ProductId }));
            AssertStatus(HttpStatusCode.NotFound, await WithApiKey().GetAsync(url));

            AssertStatus(HttpStatusCode.NotFound, await WithApiKey().GetAsync("/api/v1/landing/landing-by-product/no-existe"));
        }

        [Fact]
        public async Task Visibility_toggle_permissions_and_not_found()
        {
            var admin = await AsAdminAsync();
            var setup = await CreateSetupAsync(admin);
            var agent = await AsAsync(await CreateUserAsync(admin, Roles.Agent, setup.CampaignId));

            AssertStatus(HttpStatusCode.Forbidden, await agent.PutAsJsonAsync($"/api/v1/landingPW/{setup.LandingId}", new { isVisible = false }));
            AssertStatus(HttpStatusCode.NotFound, await admin.PutAsJsonAsync($"/api/v1/landingPW/{Guid.NewGuid()}", new { isVisible = true }));
        }

        [Fact]
        public async Task Landings_by_user()
        {
            var admin = await AsAdminAsync();
            var mine = await CreateSetupAsync(admin);
            var other = await CreateSetupAsync(admin);
            var agent = await CreateUserAsync(admin, Roles.Agent, mine.CampaignId);
            var designer = await CreateUserAsync(admin, Roles.Designer);
            var client = await AsAsync(agent);

            var ids = (await ReadAsync(await client.GetAsync($"/api/v1/landing/landingsbyuserId/{agent.UserId}")))
                .AsArray().Select(l => l!["id"]!.GetValue<Guid>()).ToList();
            Assert.Contains(mine.LandingId, ids);
            Assert.DoesNotContain(other.LandingId, ids);

            AssertStatus(HttpStatusCode.Forbidden, await client.GetAsync($"/api/v1/landing/landingsbyuserId/{designer.UserId}"));

            // El diseñador ve todas las landings.
            var designerIds = (await ReadAsync(await (await AsAsync(designer)).GetAsync($"/api/v1/landing/landingsbyuserId/{designer.UserId}")))
                .AsArray().Select(l => l!["id"]!.GetValue<Guid>()).ToList();
            Assert.Contains(other.LandingId, designerIds);
        }
    }
}
