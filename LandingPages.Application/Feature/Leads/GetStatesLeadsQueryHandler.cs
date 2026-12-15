using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Leads;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    public class GetStatesLeadsQueryHandler : IQueryHandler<GetStatesLeadsQuery, List<StateLeadVm>>
    {
        private readonly IStateLeadRepository _stateleadRepository;

        public GetStatesLeadsQueryHandler(IStateLeadRepository stateLeadRepository)
        {
            _stateleadRepository = stateLeadRepository;
        }

        public async Task<Result<List<StateLeadVm>>> Handle(GetStatesLeadsQuery request, CancellationToken cancellationToken)
        {
            var states = await _stateleadRepository
            .FindAllAsQueryable()
            .Select(response => new StateLeadVm(
                response.Id,
                response.StateManagement,
                response.Created
                ))
            .ToListAsync(cancellationToken);

            return Result.Success(states);
        }
    }
}
