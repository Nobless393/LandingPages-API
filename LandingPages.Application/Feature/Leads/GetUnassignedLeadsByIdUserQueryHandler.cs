using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Leads.Errors;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Leads;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Identities.Errors;
using LandingPages.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    public class GetUnassignedLeadsByIdUserQueryHandler : IQueryHandler<GetUnassignedLeadsByIdUserQuery, List<LeadTempDto>>
    {
        private readonly ILeadRepository _leadRepository;
        private readonly IUserCampaignRepository _userCampaignRepository;
        private readonly UserManager<User> _userManager;
        private readonly ICurrentUser _currentUser;

        public GetUnassignedLeadsByIdUserQueryHandler(
            ILeadRepository leadRepository,
            IUserCampaignRepository userCampaignRepository,
            UserManager<User> userManager,
            ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _leadRepository = leadRepository;
            _userCampaignRepository = userCampaignRepository;
            _userManager = userManager;
        }

        public async Task<Result<List<LeadTempDto>>> Handle(GetUnassignedLeadsByIdUserQuery request, CancellationToken cancellationToken)
        {
            if (!LeadAccess.CanQueryUser(_currentUser, request.UserId))
                return LeadErrors.Forbidden;

            var user = await _userManager.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

            if (user is null)
                return AuthErrors.UserNotFound;

            bool isAdmin = user.UserRoles.Any(ur => ur.Role.Name!.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                        || user.UserRoles.Any(ur => ur.Role.Name!.Equals("Manager", StringComparison.OrdinalIgnoreCase));

            IQueryable<LandingPages.Domain.Entities.Lead> leadsQuery;

            if (isAdmin)
            {
                leadsQuery = _leadRepository.FindAllAsQueryable()
                    .Where(l => l.AssignedTo == null);
            }
            else
            {
                var campaignIds = await _userCampaignRepository.FindAllAsQueryable()
                    .Where(uc => uc.UserId == request.UserId)
                    .Select(uc => uc.CampaignId)
                    .ToListAsync(cancellationToken);

                if (campaignIds.Count == 0)
                    return Result.Success(new List<LeadTempDto>());

                leadsQuery = _leadRepository.FindAllAsQueryable()
                    .Where(l => l.AssignedTo == null && campaignIds.Contains((int)l.CampaignId!));
            }

            var unassignedLeads = await leadsQuery
                .Include(l => l.Landing)
                .Include(l => l.Campaign)
                    .ThenInclude(c => c.ProductCampaigns)
                        .ThenInclude(pc => pc.Product)
                .Include(l => l.ManagementLead)
                .Include(i => i.LeadStatusHistories)
                .Select(response => new LeadTempDto
                {
                    LeadId = response.Id,
                    Landing = response.Landing != null ? new LandingTempDto(
                        response.Landing.Id,
                        response.Landing.TemplateName
                    ) : null,
                    Campaign = response.Campaign != null ? new CampaignLeadsDto(
                        response.Campaign.Id,
                        response.Campaign.Name,
                        response.Campaign.IsActive
                    ) : null,
                    AssignedTo = response.AssignedTo,
                    MangementLeadId = response.ManagementLeadId,
                    ManagementName = response.ManagementLead != null ? response.ManagementLead.StateManagement : null,
                    ResponseDataJson = response.ResponseDataJson,
                    LastModified = response.LeadStatusHistories
                        .OrderByDescending(h => h.Created)
                        .Select(h => h.Created)
                        .FirstOrDefault()
                })
                .OrderByDescending(o => o.LastModified)
                .ToListAsync(cancellationToken);

            return Result.Success(unassignedLeads);
        }
    }
}
