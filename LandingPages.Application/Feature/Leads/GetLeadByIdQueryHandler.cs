using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Leads;
using LandingPages.Contracts.Leads.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    internal class GetLeadByIdQueryHandler : IQueryHandler<GetLeadByIdQuery, LeadTempDto>
    {
        private readonly ILeadRepository _leadRepository;
        private readonly ICurrentUser _currentUser;

        public GetLeadByIdQueryHandler(ILeadRepository leadRepository, ICurrentUser currentUser)
        {
            _leadRepository = leadRepository;
            _currentUser = currentUser;
        }

        public async Task<Result<LeadTempDto>> Handle(GetLeadByIdQuery request, CancellationToken cancellationToken)
        {
            var leadDto = await _leadRepository
                .FindAllAsQueryable()
                .AsNoTracking()
                .Include(l => l.Landing)
                .Include(l => l.Campaign)
                    .ThenInclude(c => c.ProductCampaigns)
                        .ThenInclude(pc => pc.Product)
                .Include(l => l.ManagementLead)
                .Where(l => l.Id == request.LeadId)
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
                    ResponseDataJson = response.ResponseDataJson
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (leadDto is null)
                return LeadErrors.LeadNotFound;

            if (!_currentUser.IsSupervisor && leadDto.AssignedTo != _currentUser.UserId)
                return LeadErrors.Forbidden;

            return Result.Success(leadDto);
        }
    }
}
