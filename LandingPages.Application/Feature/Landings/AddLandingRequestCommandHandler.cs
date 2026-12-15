using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Landings
{
    public class AddLandingRequestCommandHandler(
        ILandingRepository landingRepository,
        ICampaignRepository campaignRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IFileValidator fileValidator) : ICommandHandler<AddLandingRequestCommand, LandingResponse>
    {
        public async Task<Result<LandingResponse>> Handle(
            AddLandingRequestCommand request,
            CancellationToken cancellationToken)
        {
            var landingReq = request.landingRequest;

            var validationResult = fileValidator.ValidateImage(landingReq.Image);
            if (validationResult.IsFailure)
                return validationResult.Error;

            var campaignExists = await campaignRepository
                .FindAsQueryable(c => c.Id == landingReq.CampaignId)
                .AnyAsync(cancellationToken);
            if (!campaignExists)
                return CampaignErrors.CampaignNotFound;

            var nameTaken = await landingRepository
                .FindAsQueryable(c => c.TemplateName.ToLower() == landingReq.TemplateName.ToLower())
                .AnyAsync(cancellationToken);
            if (nameTaken)
                return LandingErrors.LandingAlreadyExist;

            // La imagen es opcional.
            string? imageUrl = landingReq.Image is { Length: > 0 }
                ? await LandingImageStorage.SaveAsync(landingReq.Image, cancellationToken)
                : null;

            var landing = new Landing
            {
                TemplateName = landingReq.TemplateName,
                Title = landingReq.Title,
                Description = landingReq.Description,
                Image = imageUrl,
                FormDefinitionJson = landingReq.FormDefinitionJson,
                State = landingReq.State,
                IsVisible = false,
                CampaignId = landingReq.CampaignId,
                Created = DateTimeOffset.UtcNow,
                CreatedBy = currentUser.Id
            };

            landingRepository.AddEntity(landing);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                LandingImageStorage.Delete(imageUrl); // no dejar archivos huérfanos
                throw;
            }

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
