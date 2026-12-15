using FluentValidation;
using LandingPages.Application.Feature.Campaigns;
using LandingPages.Application.Feature.Cookies;
using LandingPages.Application.Feature.Landings;
using LandingPages.Application.Feature.Leads;
using LandingPages.Application.Feature.LeadStatusHistories;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;

namespace LandingPages.Application.Validators
{
    // Se ejecutan automáticamente con ValidationBehavior antes de cada handler.

    internal sealed class AddLeadRequestCommandValidator : AbstractValidator<AddLeadRequestCommand>
    {
        public AddLeadRequestCommandValidator()
        {
            RuleFor(x => x.leadRequest).NotNull();
            RuleFor(x => x.leadRequest.ResponseDataJson)
                .MaximumLength(20_000)
                .MustBeJsonObject()
                .When(x => x.leadRequest is not null);
            RuleFor(x => x.leadRequest)
                .Must(r => r.LandingId is not null || r.CampaignId is not null || r.ProductId is not null)
                .WithMessage("Indica la landing, la campaña o el producto del lead.")
                .When(x => x.leadRequest is not null);
        }
    }

    internal sealed class UpdateLeadStatusCommandValidator : AbstractValidator<UpdateLeadStatusCommand>
    {
        public UpdateLeadStatusCommandValidator()
        {
            RuleFor(x => x.LeadId).NotEmpty();
            RuleFor(x => x.LeadRequest).NotNull();
            RuleFor(x => x.LeadRequest.ResponseDataJson)
                .MaximumLength(20_000)
                .MustBeJsonObject()
                .When(x => x.LeadRequest is not null);
        }
    }

    internal sealed class AssignUserToLeadCommandValidator : AbstractValidator<AssignUserToLeadCommand>
    {
        public AssignUserToLeadCommandValidator()
        {
            RuleFor(x => x.Request.LeadId).NotEmpty();
            RuleFor(x => x.Request.UserId).NotEmpty();
        }
    }

    internal sealed class AddLeadStatusHistoryCommandValidator : AbstractValidator<AddLeadStatusHistoryCommand>
    {
        public AddLeadStatusHistoryCommandValidator()
        {
            RuleFor(x => x.Request.LeadId).NotEmpty();
            RuleFor(x => x.Request.ManagementLeadId).GreaterThan(0);
            RuleFor(x => x.Request.Description).MaximumLength(2_000);
        }
    }

    internal sealed class CampaignRequestValidator : AbstractValidator<CampaignRequest>
    {
        public CampaignRequestValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
            RuleFor(x => x.ProductId).GreaterThan(0).WithMessage("Selecciona un producto.");
        }
    }

    internal sealed class AddCampaignRequestCommandValidator : AbstractValidator<AddCampaignRequestCommand>
    {
        public AddCampaignRequestCommandValidator()
            => RuleFor(x => x.CampaignRequest).NotNull().SetValidator(new CampaignRequestValidator());
    }

    internal sealed class UpdateCampaignCommandValidator : AbstractValidator<UpdateCampaignCommand>
    {
        public UpdateCampaignCommandValidator()
        {
            RuleFor(x => x.CampaignId).GreaterThan(0);
            RuleFor(x => x.CampaignRequest).NotNull().SetValidator(new CampaignRequestValidator());
        }
    }

    internal sealed class LandingRequestValidator : AbstractValidator<LandingRequest>
    {
        public LandingRequestValidator()
        {
            RuleFor(x => x.TemplateName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
            RuleFor(x => x.Description).MaximumLength(2_000);
            RuleFor(x => x.CampaignId).GreaterThan(0).WithMessage("Selecciona una campaña.");
            RuleFor(x => x.FormDefinitionJson).MaximumLength(50_000).MustBeJsonObject();
        }
    }

    internal sealed class AddLandingRequestCommandValidator : AbstractValidator<AddLandingRequestCommand>
    {
        public AddLandingRequestCommandValidator()
            => RuleFor(x => x.landingRequest).NotNull().SetValidator(new LandingRequestValidator());
    }

    internal sealed class UpdateLandingCommandValidator : AbstractValidator<UpdateLandingCommand>
    {
        public UpdateLandingCommandValidator()
        {
            RuleFor(x => x.LandingId).NotEmpty();
            RuleFor(x => x.landingRequest).NotNull().SetValidator(new LandingRequestValidator());
        }
    }

    internal sealed class RegisterCookieCommandValidator : AbstractValidator<RegisterCookieCommand>
    {
        public RegisterCookieCommandValidator()
        {
            RuleFor(x => x.Request).NotNull();
            RuleFor(x => x.Request.Browser).MaximumLength(200);
            RuleFor(x => x.Request.Os).MaximumLength(200);
            RuleFor(x => x.Request.Device).MaximumLength(200);
            RuleFor(x => x.Request.Referer).MaximumLength(2_000);
            RuleFor(x => x.Request.ScreenResolution).MaximumLength(50);
            RuleFor(x => x.Request.SessionId).MaximumLength(200);
            RuleFor(x => x.Request.TimeOnPage).GreaterThanOrEqualTo(0);
        }
    }
}
