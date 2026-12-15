using LandingPages.Contracts.Landings.Errors;
using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Landings
{
    internal class GetLandingByIdQueryHandler : IQueryHandler<GetLandingByIdQuery, LandingProd>
    {
        private readonly ILandingRepository _landingRepository;

        public GetLandingByIdQueryHandler(ILandingRepository landingRepository)
        {
            _landingRepository = landingRepository;
        }

        public async Task<Result<LandingProd>> Handle(GetLandingByIdQuery request, CancellationToken cancellationToken)
        {
            var landing = await _landingRepository
                .FindAsQueryable(src => src.Id == request.LandingId)
                .Include(i => i.Campaign)
                    .ThenInclude(th => th.ProductCampaigns)
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == request.LandingId, cancellationToken);

            if (landing is null)
                return LandingErrors.LandingNotFound;

            return Result.Success(new LandingProd(
                landing.Id,
                landing.TemplateName,
                landing.Title,
                landing.Description,
                landing.Image,
                landing.State,
                landing.IsVisible,
                landing.FormDefinitionJson,
                new CampaignNoProdDto(
                    landing.CampaignId,
                    landing.Campaign.Name,
                    landing.Campaign.IsActive)
            ));
        }
    }
}
