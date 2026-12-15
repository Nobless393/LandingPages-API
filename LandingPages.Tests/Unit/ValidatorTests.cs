using FluentValidation.TestHelper;
using LandingPages.Application.Feature.Campaigns;
using LandingPages.Application.Feature.Cookies;
using LandingPages.Application.Feature.Landings;
using LandingPages.Application.Feature.Leads;
using LandingPages.Application.Feature.LeadStatusHistories;
using LandingPages.Application.Feature.Products;
using LandingPages.Application.Validators;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Cookies;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Leads;
using LandingPages.Contracts.LeadStatusHistories;
using LandingPages.Contracts.Product;

namespace LandingPages.Tests.Unit
{
    public class ValidatorTests
    {
        private static LeadRequest Lead(string json = "{\"nombre\":\"Ana\"}", Guid? landingId = null, int? campaignId = null, int? productId = 1)
            => new(landingId, campaignId, null, 0, json, productId, true);

        private static LandingRequest Landing(string name = "landing", string title = "Título", int campaignId = 1, string form = "{\"fields\":[]}")
            => new() { TemplateName = name, Title = title, Description = "d", CampaignId = campaignId, FormDefinitionJson = form, State = true };

        // ---------- Lead ----------

        [Fact]
        public void Valid_lead_passes()
            => new AddLeadRequestCommandValidator().TestValidate(new AddLeadRequestCommand(Lead(), "1.1.1.1"))
                .ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("no es json")]
        [InlineData("[1,2]")]
        [InlineData("\"texto\"")]
        [InlineData("{\"a\":")]
        public void Lead_json_must_be_an_object(string json)
            => new AddLeadRequestCommandValidator().TestValidate(new AddLeadRequestCommand(Lead(json), null))
                .ShouldHaveValidationErrorFor(x => x.leadRequest.ResponseDataJson);

        [Fact]
        public void Lead_json_has_a_size_limit()
        {
            var json = "{\"a\":\"" + new string('x', 20_001) + "\"}";
            new AddLeadRequestCommandValidator().TestValidate(new AddLeadRequestCommand(Lead(json), null))
                .ShouldHaveValidationErrorFor(x => x.leadRequest.ResponseDataJson);
        }

        [Fact]
        public void Lead_needs_landing_campaign_or_product()
            => new AddLeadRequestCommandValidator().TestValidate(new AddLeadRequestCommand(Lead(productId: null), null))
                .ShouldHaveValidationErrorFor(x => x.leadRequest);

        [Fact]
        public void Update_lead_requires_id_and_valid_json()
        {
            var result = new UpdateLeadStatusCommandValidator().TestValidate(new UpdateLeadStatusCommand(Guid.Empty, Lead("x")));
            result.ShouldHaveValidationErrorFor(x => x.LeadId);
            result.ShouldHaveValidationErrorFor(x => x.LeadRequest.ResponseDataJson);
        }

        [Fact]
        public void Assign_user_requires_both_ids()
        {
            var result = new AssignUserToLeadCommandValidator().TestValidate(new AssignUserToLeadCommand(new AssignUserToLeadRequest(Guid.Empty, Guid.Empty)));
            result.ShouldHaveValidationErrorFor(x => x.Request.LeadId);
            result.ShouldHaveValidationErrorFor(x => x.Request.UserId);
        }

        [Fact]
        public void Status_history_requires_lead_status_and_short_description()
        {
            var request = new LeadStatusHistoryRequest { LeadId = Guid.Empty, ManagementLeadId = 0, Description = new string('x', 2_001) };
            var result = new AddLeadStatusHistoryCommandValidator().TestValidate(new AddLeadStatusHistoryCommand(request));
            result.ShouldHaveValidationErrorFor(x => x.Request.LeadId);
            result.ShouldHaveValidationErrorFor(x => x.Request.ManagementLeadId);
            result.ShouldHaveValidationErrorFor(x => x.Request.Description);
        }

        // ---------- Campaign ----------

        [Fact]
        public void Valid_campaign_passes()
            => new AddCampaignRequestCommandValidator().TestValidate(new AddCampaignRequestCommand(new CampaignRequest("Navidad", true, 1)))
                .ShouldNotHaveAnyValidationErrors();

        [Fact]
        public void Campaign_needs_name_and_product()
        {
            var result = new AddCampaignRequestCommandValidator().TestValidate(new AddCampaignRequestCommand(new CampaignRequest("", true, 0)));
            result.ShouldHaveValidationErrorFor(x => x.CampaignRequest.Name);
            result.ShouldHaveValidationErrorFor(x => x.CampaignRequest.ProductId);
        }

        [Fact]
        public void Update_campaign_needs_valid_id()
            => new UpdateCampaignCommandValidator().TestValidate(new UpdateCampaignCommand(0, new CampaignRequest("x", true, 1)))
                .ShouldHaveValidationErrorFor(x => x.CampaignId);

        // ---------- Landing ----------

        [Fact]
        public void Valid_landing_passes()
            => new AddLandingRequestCommandValidator().TestValidate(new AddLandingRequestCommand(Landing()))
                .ShouldNotHaveAnyValidationErrors();

        [Fact]
        public void Landing_needs_name_title_campaign_and_json_form()
        {
            var result = new AddLandingRequestCommandValidator().TestValidate(new AddLandingRequestCommand(Landing("", "", 0, "no")));
            result.ShouldHaveValidationErrorFor(x => x.landingRequest.TemplateName);
            result.ShouldHaveValidationErrorFor(x => x.landingRequest.Title);
            result.ShouldHaveValidationErrorFor(x => x.landingRequest.CampaignId);
            result.ShouldHaveValidationErrorFor(x => x.landingRequest.FormDefinitionJson);
        }

        [Fact]
        public void Update_landing_needs_id()
            => new UpdateLandingCommandValidator().TestValidate(new UpdateLandingCommand(Guid.Empty, Landing()))
                .ShouldHaveValidationErrorFor(x => x.LandingId);

        // ---------- Product / Cookie ----------

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Product_needs_name(string? name)
            => new AddProductCommandValidator().TestValidate(new AddProductCommand(new ProductRequest(name!)))
                .ShouldHaveValidationErrorFor(x => x.Request.Name);

        [Fact]
        public void Cookie_rejects_negative_time_and_long_values()
        {
            var request = new CookiesRequest { TimeOnPage = -1, Browser = new string('x', 201), Accepted = true };
            var result = new RegisterCookieCommandValidator().TestValidate(new RegisterCookieCommand(request, "", "", ""));
            result.ShouldHaveValidationErrorFor(x => x.Request.TimeOnPage);
            result.ShouldHaveValidationErrorFor(x => x.Request.Browser);
        }

        [Fact]
        public void Valid_cookie_passes()
            => new RegisterCookieCommandValidator().TestValidate(new RegisterCookieCommand(new CookiesRequest { Accepted = true, TimeOnPage = 10 }, "", "", ""))
                .ShouldNotHaveAnyValidationErrors();
    }
}
