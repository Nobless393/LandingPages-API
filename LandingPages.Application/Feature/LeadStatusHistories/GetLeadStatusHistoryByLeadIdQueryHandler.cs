using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.LeadStatusHistories;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Leads.Errors;

namespace LandingPages.Application.Feature.LeadStatusHistories
{
    public class GetLeadStatusHistoryByLeadIdQueryHandler : IQueryHandler<GetLeadStatusHistoryByLeadIdQuery, List<LeadStatusHistoryVm>>
    {
        private readonly ILeadStatusHistoryRepository _leadStatusHistoryRepository;
        private readonly ILeadRepository _leadRepository;
        private readonly ICurrentUser _currentUser;

        public GetLeadStatusHistoryByLeadIdQueryHandler(
            ILeadStatusHistoryRepository leadStatusHistoryRepository,
            ILeadRepository leadRepository,
            ICurrentUser currentUser)
        {
            _leadStatusHistoryRepository = leadStatusHistoryRepository;
            _leadRepository = leadRepository;
            _currentUser = currentUser;
        }

        public async Task<Result<List<LeadStatusHistoryVm>>> Handle(GetLeadStatusHistoryByLeadIdQuery request, CancellationToken cancellationToken)
        {
            var lead = await _leadRepository
                .FindAsQueryable(l => l.Id == request.LeadId)
                .AsNoTracking()
                .FirstOrDefaultAsync(cancellationToken);

            if (lead is null)
                return LeadErrors.LeadNotFound;

            if (!LeadAccess.CanAccess(_currentUser, lead))
                return LeadErrors.Forbidden;

            var histories = await _leadStatusHistoryRepository
                .FindAsQueryable(x => x.LeadId == request.LeadId)
                .AsNoTracking()
                .OrderByDescending(x => x.Created)
                .Select(x => new LeadStatusHistoryVm
                {
                    Id = x.Id,
                    LeadId = x.LeadId,
                    ManagementLeadId = x.ManagementLeadId,
                    Description = x.Description,
                    LastModified = x.Created
                })
                .ToListAsync(cancellationToken);

            return Result.Success(histories);
        }
    }
}
