using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Leads;

namespace LandingPages.Application.Feature.Leads
{
    public sealed record UpdateLeadStatusCommand(Guid LeadId, LeadRequest LeadRequest) : ICommand<LeadResponse>;
}
