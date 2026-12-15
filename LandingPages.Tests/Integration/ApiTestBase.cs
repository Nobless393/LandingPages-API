using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace LandingPages.Tests
{
    /// <summary>Utilidades comunes: clientes autenticados y creación de datos de prueba.</summary>
    public abstract class ApiTestBase(ApiFactory factory)
    {
        protected ApiFactory Factory { get; } = factory;

        protected HttpClient Anonymous() => Factory.CreateClient();

        protected HttpClient WithApiKey()
        {
            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Api-Key", ApiFactory.ApiKey);
            return client;
        }

        protected async Task<JsonNode> LoginAsync(string userName, string password)
        {
            var login = await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName, password });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            return await ReadAsync(login);
        }

        protected async Task<HttpClient> AsUserAsync(string userName, string password)
        {
            var body = await LoginAsync(userName, password);
            var client = Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", body["accessToken"]!.GetValue<string>());
            return client;
        }

        protected Task<HttpClient> AsAdminAsync() => AsUserAsync(ApiFactory.AdminUser, ApiFactory.AdminPassword);

        protected Task<HttpClient> AsAsync(TestUser user) => AsUserAsync(user.UserName, user.Password);

        protected static async Task<JsonNode> ReadAsync(HttpResponseMessage response)
            => JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

        protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..8]}";

        protected static void AssertStatus(HttpStatusCode expected, HttpResponseMessage response)
            => Assert.True(response.StatusCode == expected,
                $"Esperado {(int)expected} {expected}, recibido {(int)response.StatusCode} {response.StatusCode}: {response.Content.ReadAsStringAsync().Result}");

        // ---------- datos de prueba ----------

        protected record Setup(int ProductId, int CampaignId, Guid LandingId, string ProductName, string CampaignName, string LandingName);

        public record TestUser(Guid UserId, string UserName, string Password, string Email, Guid RoleId);

        protected static MultipartFormDataContent LandingForm(string name, int campaignId, byte[]? image = null, string imageName = "foto.png", string formJson = "{\"fields\":[\"nombre\",\"email\"]}")
        {
            var form = new MultipartFormDataContent
            {
                { new StringContent(name), "TemplateName" },
                { new StringContent("Título"), "Title" },
                { new StringContent("Descripción"), "Description" },
                { new StringContent(formJson), "FormDefinitionJson" },
                { new StringContent("true"), "State" },
                { new StringContent(campaignId.ToString()), "CampaignId" }
            };
            if (image is not null)
            {
                var file = new ByteArrayContent(image);
                file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                form.Add(file, "Image", imageName);
            }
            return form;
        }

        protected static byte[] PngBytes(int width = 50, int height = 50) => TestImages.Png(width, height);

        protected async Task<int> CreateProductAsync(HttpClient admin, string? name = null)
        {
            var response = await admin.PostAsJsonAsync("/api/v1/product/", new { name = name ?? Unique("Producto") });
            AssertStatus(HttpStatusCode.Created, response);
            return (await ReadAsync(response))["id"]!.GetValue<int>();
        }

        protected async Task<int> CreateCampaignAsync(HttpClient admin, int productId, string? name = null, bool isActive = true)
        {
            var response = await admin.PostAsJsonAsync("/api/v1/campaign/addcampaign",
                new { name = name ?? Unique("Campaña"), isActive, productId });
            AssertStatus(HttpStatusCode.Created, response);
            return (await ReadAsync(response)).GetValue<int>();
        }

        protected async Task<Guid> CreateLandingAsync(HttpClient admin, int campaignId, string? name = null, bool visible = true, byte[]? image = null)
        {
            using var form = LandingForm(name ?? Unique("landing"), campaignId, image);
            var response = await admin.PostAsync("/api/v1/landing/addlanding", form);
            AssertStatus(HttpStatusCode.Created, response);
            var landingId = (await ReadAsync(response))["landingId"]!.GetValue<Guid>();

            if (visible)
                AssertStatus(HttpStatusCode.OK, await admin.PutAsJsonAsync($"/api/v1/landingPW/{landingId}", new { isVisible = true }));

            return landingId;
        }

        protected async Task<Setup> CreateSetupAsync(HttpClient admin)
        {
            var productName = Unique("Producto");
            var campaignName = Unique("Campaña");
            var landingName = Unique("landing");
            var productId = await CreateProductAsync(admin, productName);
            var campaignId = await CreateCampaignAsync(admin, productId, campaignName);
            var landingId = await CreateLandingAsync(admin, campaignId, landingName);
            return new Setup(productId, campaignId, landingId, productName, campaignName, landingName);
        }

        protected async Task<Guid> RoleIdAsync(HttpClient admin, string roleName)
        {
            var roles = await ReadAsync(await admin.GetAsync("/api/v1/role/getroles"));
            return roles.AsArray().First(r => r!["normalizedName"]!.GetValue<string>() == roleName)!["roleId"]!.GetValue<Guid>();
        }

        protected async Task<TestUser> CreateUserAsync(HttpClient admin, string roleName, params int[] campaignIds)
        {
            var roleId = await RoleIdAsync(admin, roleName);
            var userName = Unique(roleName.ToLower());
            var email = $"{userName}@test.com";

            var register = await admin.PostAsJsonAsync("/api/v1/user/registeruser",
                new { names = "Test", lastNames = "User", userName, email, roleId });
            AssertStatus(HttpStatusCode.OK, register);
            var body = await ReadAsync(register);
            var user = new TestUser(body["userId"]!.GetValue<Guid>(), userName, body["temporaryPassword"]!.GetValue<string>(), email, roleId);

            if (campaignIds.Length > 0)
                AssertStatus(HttpStatusCode.OK, await UpdateUserAsync(admin, user, campaignIds: campaignIds));

            return user;
        }

        protected static Task<HttpResponseMessage> UpdateUserAsync(HttpClient admin, TestUser user, string? userName = null, string? email = null, bool isActive = true, int[]? campaignIds = null, Guid? roleId = null)
            => admin.PutAsJsonAsync("/api/v1/user/updateuser", new
            {
                userId = user.UserId,
                roleId = roleId ?? user.RoleId,
                email = email ?? user.Email,
                name = "Test",
                lastName = "User",
                userName = userName ?? user.UserName,
                isActive,
                campaignIds
            });

        protected static object NewLead(Guid? landingId = null, int? campaignId = null, int? productId = null,
            string json = "{\"nombre\":\"Ana\",\"email\":\"ana@test.com\"}", bool acceptedTerms = true)
            => new
            {
                landingId,
                campaignId,
                assignedTo = (Guid?)null,
                managementLeadId = 0,
                responseDataJson = json,
                productId,
                hasAcceptedTerms = acceptedTerms
            };

        protected async Task<JsonNode> CreateLeadAsync(object lead)
        {
            var response = await WithApiKey().PostAsJsonAsync("/api/v1/lead/addlead", lead);
            AssertStatus(HttpStatusCode.Created, response);
            return await ReadAsync(response);
        }
    }
}
