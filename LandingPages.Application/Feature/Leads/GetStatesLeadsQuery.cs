using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Leads;

namespace LandingPages.Application.Feature.Leads
{
    public sealed record GetStatesLeadsQuery : IQuery<List<StateLeadVm>>;
}
