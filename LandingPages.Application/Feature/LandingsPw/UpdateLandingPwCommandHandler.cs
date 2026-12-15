using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.LandingsPw
{
    public class UpdateLandingPwCommandHandler : ICommandHandler<UpdateLandingPwCommand>
    {
        private readonly ILandingRepository _landingRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUser _currentUser;

        public UpdateLandingPwCommandHandler(
            ILandingRepository landingRepository,
            IUnitOfWork unitOfWork,
            ICurrentUser currentUser)
        {
            _landingRepository = landingRepository;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<Result> Handle(UpdateLandingPwCommand request, CancellationToken cancellationToken)
        {
            var landing = await _landingRepository
                .FindAsQueryable(l => l.Id == request.LandingId)
                .Include(l => l.Campaign)
                    .ThenInclude(c => c.ProductCampaigns)
                .FirstOrDefaultAsync(cancellationToken);

            if (landing is null)
                return LandingErrors.LandingNotFound;

            if (request.IsVisible && landing.Campaign?.ProductCampaigns != null)
            {
                var productIds = landing.Campaign.ProductCampaigns
                    .Select(pc => pc.ProductId)
                    .ToList();

                var existingVisibleLandings = await _landingRepository
                    .FindAsQueryable(l =>
                        l.Id != landing.Id &&
                        l.IsVisible &&
                        l.Campaign.ProductCampaigns.Any(pc => productIds.Contains(pc.ProductId)))
                    .Include(l => l.Campaign)
                    .ToListAsync(cancellationToken);

                foreach (var existingLanding in existingVisibleLandings)
                {
                    existingLanding.IsVisible = false;
                    existingLanding.LastModifiedBy = _currentUser.Id;
                    existingLanding.LastModified = DateTimeOffset.UtcNow;
                    _landingRepository.Update(existingLanding);
                }
            }

            landing.IsVisible = request.IsVisible;
            landing.LastModifiedBy = _currentUser.Id;
            landing.LastModified = DateTimeOffset.UtcNow;

            _landingRepository.Update(landing);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }
}
