using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Identities.Errors;
using LandingPages.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;

namespace LandingPages.Application.Feature.Landings
{
    public class GetLandingsByUserIdQueryHandler : IQueryHandler<GetLandingsByUserIdQuery, List<LandingProd>>
    {
        private readonly ILandingRepository _landingRepository;
        private readonly IUserCampaignRepository _userCampaignRepository;
        private readonly UserManager<User> _userManager;
        private readonly ICurrentUser _currentUser;

        public GetLandingsByUserIdQueryHandler(
            ILandingRepository landingRepository,
            IUserCampaignRepository userCampaignRepository,
            UserManager<User> userManager,
            ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _landingRepository = landingRepository;
            _userCampaignRepository = userCampaignRepository;
            _userManager = userManager;
        }

        public async Task<Result<List<LandingProd>>> Handle(GetLandingsByUserIdQuery request, CancellationToken cancellationToken)
        {
            if (!LeadAccess.CanQueryUser(_currentUser, request.UserId))
                return AuthErrors.Forbidden;

            var user = await _userManager.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

            if (user is null)
                return AuthErrors.UserNotFound;

            bool canViewAllLandings = user.UserRoles.Any(ur => ur.Role.Name!.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                || user.UserRoles.Any(ur => ur.Role.Name!.Equals("Manager", StringComparison.OrdinalIgnoreCase))
                || user.UserRoles.Any(ur => ur.Role.Name!.Equals("Designer", StringComparison.OrdinalIgnoreCase));

            List<LandingProd> landings;

            if (canViewAllLandings)
            {
                landings = await _landingRepository
                    .FindAllAsQueryable()
                    .Select(l => new LandingProd(
                        l.Id,
                        l.TemplateName,
                        l.Title,
                        l.Description,
                        l.Image,
                        l.State,
                        l.IsVisible,
                        l.FormDefinitionJson,
                        new CampaignNoProdDto(
                            l.CampaignId,
                            l.Campaign.Name,
                            l.Campaign.IsActive)
                    ))
                    .ToListAsync(cancellationToken);
            }
            else
            {
                var assignedCampaignIds = await _userCampaignRepository
                    .FindAllAsQueryable()
                    .Where(uc => uc.UserId == request.UserId)
                    .Select(uc => uc.CampaignId)
                    .ToListAsync(cancellationToken);

                if (assignedCampaignIds.Count == 0)
                    return Result.Success(new List<LandingProd>());

                landings = await _landingRepository
                    .FindAllAsQueryable()
                    .Where(l => l.State && assignedCampaignIds.Contains(l.CampaignId))
                    .Select(l => new LandingProd(
                        l.Id,
                        l.TemplateName,
                        l.Title,
                        l.Description,
                        l.Image,
                        l.State,
                        l.IsVisible,
                        l.FormDefinitionJson,
                        new CampaignNoProdDto(
                            l.CampaignId,
                            l.Campaign.Name,
                            l.Campaign.IsActive)
                    ))
                    .ToListAsync(cancellationToken);
            }

            return Result.Success(landings);
        }
    }
}
