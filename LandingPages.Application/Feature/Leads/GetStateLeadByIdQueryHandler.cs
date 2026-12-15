using LandingPages.Contracts.LeadStatusHistories.Errors;
using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Leads;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    public class GetStateLeadByIdQueryHandler : IQueryHandler<GetStateLeadByIdQuery, StateLeadVm>
    {
        private readonly IStateLeadRepository _stateLeadRepository;

        public GetStateLeadByIdQueryHandler(IStateLeadRepository stateLeadRepository)
        {
            _stateLeadRepository = stateLeadRepository;
        }

        public async Task<Result<StateLeadVm>> Handle(GetStateLeadByIdQuery request, CancellationToken cancellationToken)
        {
            var leadState = await _stateLeadRepository
                .FindAsQueryable(src => src.Id == request.StateLeadId)
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == request.StateLeadId, cancellationToken);

            if (leadState is null)
                return LeadHistoriesErrors.StatusNotFound;

            return Result.Success(new StateLeadVm(
                leadState.Id,
                leadState.StateManagement,
                leadState.Created
            ));
        }
    }
}
