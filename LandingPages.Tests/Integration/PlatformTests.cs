using System.Net;
using System.Net.Http.Json;

namespace LandingPages.Tests
{
    public class PlatformTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
    {
        [Fact]
        public async Task Cookie_consent_requires_api_key()
        {
            var cookie = new { accepted = true, browser = "Chrome", os = "Windows", device = "PC", sessionId = "abc", timeOnPage = 12 };
            AssertStatus(HttpStatusCode.Created, await WithApiKey().PostAsJsonAsync("/api/v1/cookies/register-cookie", cookie));
            AssertStatus(HttpStatusCode.Created, await WithApiKey().PostAsJsonAsync("/api/v1/cookies/register-cookie", new { accepted = false }));
            AssertStatus(HttpStatusCode.Unauthorized, await Anonymous().PostAsJsonAsync("/api/v1/cookies/register-cookie", cookie));
            AssertStatus(HttpStatusCode.BadRequest, await WithApiKey().PostAsJsonAsync("/api/v1/cookies/register-cookie", new { accepted = true, timeOnPage = -5 }));
        }

        [Fact]
        public async Task Master_data_catalogs()
        {
            var client = WithApiKey();
            Assert.NotEmpty((await ReadAsync(await client.GetAsync("/api/v1/master/countries"))).AsArray());
            Assert.NotEmpty((await ReadAsync(await client.GetAsync("/api/v1/master/identificationtype"))).AsArray());
            Assert.NotEmpty((await ReadAsync(await client.GetAsync("/api/v1/master/cities?countryId=co"))).AsArray());
            Assert.Empty((await ReadAsync(await client.GetAsync("/api/v1/master/cities?countryId=XX"))).AsArray());
            AssertStatus(HttpStatusCode.Unauthorized, await Anonymous().GetAsync("/api/v1/master/countries"));
        }

        [Fact]
        public async Task Lead_states_are_seeded()
        {
            var admin = await AsAdminAsync();
            var states = await ReadAsync(await admin.GetAsync("/api/v1/statelead/getstatesleads"));
            Assert.Equal(8, states.AsArray().Count);
            AssertStatus(HttpStatusCode.OK, await admin.GetAsync("/api/v1/statelead/1"));
            AssertStatus(HttpStatusCode.NotFound, await admin.GetAsync("/api/v1/statelead/99"));
            AssertStatus(HttpStatusCode.Unauthorized, await WithApiKey().GetAsync("/api/v1/statelead/getstatesleads"));
        }

        [Fact]
        public async Task Validation_errors_list_each_invalid_field()
        {
            var admin = await AsAdminAsync();
            var response = await admin.PostAsJsonAsync("/api/v1/campaign/addcampaign", new { name = "", isActive = true, productId = 0 });
            AssertStatus(HttpStatusCode.BadRequest, response);

            var errors = (await ReadAsync(response))["errors"]!.AsObject();
            Assert.Contains(errors, e => e.Key.EndsWith("Name"));
            Assert.Contains(errors, e => e.Key.EndsWith("ProductId"));
        }

        [Fact]
        public async Task Swagger_is_hidden_outside_development()
            => AssertStatus(HttpStatusCode.NotFound, await Anonymous().GetAsync("/swagger/v1/swagger.json"));

        [Fact]
        public async Task Errors_use_problem_details_format()
        {
            var admin = await AsAdminAsync();
            var response = await admin.GetAsync("/api/v1/campaign/999999");
            AssertStatus(HttpStatusCode.NotFound, response);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
            var body = await ReadAsync(response);
            Assert.Equal(404, body["status"]!.GetValue<int>());
            Assert.False(string.IsNullOrEmpty(body["detail"]!.GetValue<string>()));
        }
    }

    public class DevelopmentTests(DevelopmentApiFactory factory) : ApiTestBase(factory), IClassFixture<DevelopmentApiFactory>
    {
        [Fact]
        public async Task Swagger_is_available_in_development_and_documents_the_api()
        {
            var response = await Anonymous().GetAsync("/swagger/v1/swagger.json");
            AssertStatus(HttpStatusCode.OK, response);
            var json = await response.Content.ReadAsStringAsync();
            Assert.Contains("/api/v1/lead/addlead", json);
            Assert.Contains("X-Api-Key", json);
        }
    }

    public class RateLimitTests(LowRateLimitApiFactory factory) : ApiTestBase(factory), IClassFixture<LowRateLimitApiFactory>
    {
        [Fact]
        public async Task Public_endpoints_are_rate_limited()
        {
            var statuses = new List<HttpStatusCode>();
            for (var i = 0; i < 5; i++)
                statuses.Add((await Anonymous().PostAsJsonAsync("/api/v1/auth/login", new { userName = "x", password = "y" })).StatusCode);

            Assert.Equal(HttpStatusCode.Unauthorized, statuses[0]);
            Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
        }
    }
}
