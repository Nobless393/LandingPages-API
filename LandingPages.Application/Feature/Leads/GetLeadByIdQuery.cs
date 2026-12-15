using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Leads;

namespace LandingPages.Application.Feature.Leads
{
    public sealed record GetLeadByIdQuery(Guid LeadId) : IQuery<LeadTempDto>;
}
