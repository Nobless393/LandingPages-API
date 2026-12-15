using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Landings
{
    public class UpdateLandingCommandHandler(
        ILandingRepository landingRepository,
        ICampaignRepository campaignRepository,
        IFileValidator fileValidator,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser) : ICommandHandler<UpdateLandingCommand, LandingResponse>
    {
        public async Task<Result<LandingResponse>> Handle(UpdateLandingCommand request, CancellationToken cancellationToken)
        {
            var data = request.landingRequest;

            var landing = await landingRepository
                .FindAsQueryable(x => x.Id == request.LandingId)
                .FirstOrDefaultAsync(cancellationToken);

            if (landing is null)
                return LandingErrors.LandingNotFound;

            var nameTaken = await landingRepository
                .FindAsQueryable(l => l.Id != landing.Id && l.TemplateName.ToLower() == data.TemplateName.ToLower())
                .AnyAsync(cancellationToken);
            if (nameTaken)
                return LandingErrors.LandingAlreadyExist;

            if (data.CampaignId != landing.CampaignId)
            {
                var campaignExists = await campaignRepository
                    .FindAsQueryable(c => c.Id == data.CampaignId)
                    .AnyAsync(cancellationToken);
                if (!campaignExists)
                    return CampaignErrors.CampaignNotFound;
            }

            var validationResult = fileValidator.ValidateImage(data.Image);
            if (validationResult.IsFailure)
                return validationResult.Error;

            string? previousImage = null;
            if (data.Image is { Length: > 0 })
            {
                // Primero se guarda la nueva; la anterior solo se borra si todo sale bien.
                previousImage = landing.Image;
                landing.Image = await LandingImageStorage.SaveAsync(data.Image, cancellationToken);
            }

            landing.TemplateName = data.TemplateName;
            landing.Title = data.Title;
            landing.Description = data.Description;
            landing.FormDefinitionJson = data.FormDefinitionJson;
            landing.State = data.State;
            landing.CampaignId = data.CampaignId;
            landing.LastModifiedBy = currentUser.Id;
            landing.LastModified = DateTimeOffset.UtcNow;

            await unitOfWork.SaveChangesAsync(cancellationToken);
            LandingImageStorage.Delete(previousImage);

            return new LandingResponse(
                landing.Id,
                landing.TemplateName,
                landing.Title,
                landing.Description,
                landing.Image,
                landing.FormDefinitionJson,
                landing.State,
                landing.IsVisible,
                landing.CampaignId);
        }
    }
}
