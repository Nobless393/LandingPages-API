using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Leads;
using LandingPages.Contracts.Leads.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    public class GetLeadsByUserQueryHandler : IQueryHandler<GetLeadsByUserQuery, List<LeadTempDto>>
    {
        private readonly ILeadRepository _leadRepository;
        private readonly IUserCampaignRepository _userCampaignRepository;
        private readonly ILeadStatusHistoryRepository _leadStatusHistoryRepository;
        private readonly UserManager<User> _userManager;
        private readonly ICurrentUser _currentUser;

        public GetLeadsByUserQueryHandler(
            ILeadRepository leadRepository,
            IUserCampaignRepository userCampaignRepository,
            ILeadStatusHistoryRepository leadStatusHistoryRepository,
            UserManager<User> userManager,
            ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _leadRepository = leadRepository;
            _userCampaignRepository = userCampaignRepository;
            _leadStatusHistoryRepository = leadStatusHistoryRepository;
            _userManager = userManager;
        }

        public async Task<Result<List<LeadTempDto>>> Handle(GetLeadsByUserQuery request, CancellationToken cancellationToken)
        {
            if (!LeadAccess.CanQueryUser(_currentUser, request.UserId))
                return LeadErrors.Forbidden;

            var user = await _userManager.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

            if (user is null)
                return Domain.Identities.Errors.AuthErrors.UserNotFound;

            var roles = user.UserRoles.Select(ur => ur.Role.Name!.ToUpper()).ToList();

            IQueryable<LandingPages.Domain.Entities.Lead> leadsQuery;

            if (roles.Contains("ADMIN") || roles.Contains("MANAGER"))
            {
                leadsQuery = _leadRepository.FindAllAsQueryable()
                    .Where(w => w.AssignedTo != null);
            }
            else
            {
                leadsQuery = _leadRepository.FindAsQueryable(lead => lead.AssignedTo == request.UserId);
            }

            var leads = await leadsQuery
                .Include(l => l.Landing)
                .Include(l => l.Campaign)
                    .ThenInclude(c => c.ProductCampaigns)
                        .ThenInclude(pc => pc.Product)
                .Include(l => l.ManagementLead)
                .Include(l => l.LeadStatusHistories)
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

            return Result.Success(leads);
        }
    }
}
