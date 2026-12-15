using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Product;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Identities.Errors;
using LandingPages.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;

namespace LandingPages.Application.Feature.Campaigns
{
    public class GetCampaignsByUserIdQueryHandler : IQueryHandler<GetCampaignsByUserIdQuery, List<CampaignDto>>
    {
        private readonly IUserCampaignRepository _userCampaignRepository;
        private readonly ICampaignRepository _campaignRepository;
        private readonly IProductRepository _productRepository;
        private readonly UserManager<User> _userManager;
        private readonly ICurrentUser _currentUser;

        public GetCampaignsByUserIdQueryHandler(IUserCampaignRepository userCampaignRepository, ICampaignRepository campaignRepository, UserManager<User> userManager, IProductRepository productRepository, ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _userCampaignRepository = userCampaignRepository;
            _campaignRepository = campaignRepository;
            _productRepository = productRepository;
            _userManager = userManager;
        }

        public async Task<Result<List<CampaignDto>>> Handle(GetCampaignsByUserIdQuery request, CancellationToken cancellationToken)
        {
            if (!LeadAccess.CanQueryUser(_currentUser, request.UserId))
                return AuthErrors.Forbidden;

            var user = await _userManager.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

            if (user is null)
                return AuthErrors.UserNotFound;

            bool canViewAllCampaigns = user.UserRoles.Any(ur =>
                ur.Role.Name!.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || ur.Role.Name!.Equals("Manager", StringComparison.OrdinalIgnoreCase)
                || ur.Role.Name!.Equals("Designer", StringComparison.OrdinalIgnoreCase));

            List<CampaignDto> campaigns;

            if (canViewAllCampaigns)
            {
                campaigns = await _campaignRepository
                    .FindAllAsQueryable()
                    .Select(c => new CampaignDto(
                        c.Id,
                        c.Name,
                        c.IsActive,
                        new ProductVm(
                            c.ProductId,
                            c.ProductCampaigns.FirstOrDefault().Product.Name
                            )
                    ))
                    .ToListAsync(cancellationToken);
            }
            else
            {
                campaigns = await _userCampaignRepository
                    .FindAllAsQueryable()
                    .Where(uc => uc.UserId == request.UserId)
                    .Include(uc => uc.Campaign)
                    .Select(uc => new CampaignDto(
                        uc.Campaign.Id,
                        uc.Campaign.Name,
                        uc.Campaign.IsActive,
                        new ProductVm(
                            uc.Campaign.ProductCampaigns.FirstOrDefault().ProductId,
                            uc.Campaign.ProductCampaigns.FirstOrDefault().Product.Name
                            )
                    ))
                    .ToListAsync(cancellationToken);
            }

            return Result.Success(campaigns);
        }
    }
}
