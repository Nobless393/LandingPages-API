using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Leads;

namespace LandingPages.Application.Feature.Leads
{
    public sealed record GetStateLeadByIdQuery(int StateLeadId) : IQuery<StateLeadVm>;
}
