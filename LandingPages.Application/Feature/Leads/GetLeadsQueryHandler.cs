using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Landings;
using LandingPages.Contracts.Leads;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    public class GetLeadsQueryHandler : IQueryHandler<GetLeadsQuery, List<LeadDto>>
    {
        private readonly ILeadRepository _leadRepository;

        public GetLeadsQueryHandler(ILeadRepository leadRepository)
        {
            _leadRepository = leadRepository;
        }

        public async Task<Result<List<LeadDto>>> Handle(GetLeadsQuery request, CancellationToken cancellationToken)
        {
            var leads = await _leadRepository
            .FindAllAsQueryable()
            .Include(l => l.Landing)
            .Include(l => l.Campaign)
                .ThenInclude(l => l.ProductCampaigns)
                .Include(l => l.ManagementLead)
            .Select(response => new LeadDto
            {
                LeadId = response.Id,
                Landing = response.Landing != null ? new LandingDto(
                    response.Landing.Id,
                    response.Landing.TemplateName,
                    response.Landing.Title,
                    response.Landing.Description,
                    response.Landing.State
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
            .ToListAsync(cancellationToken);

            return Result.Success(leads);
        }
    }
}
