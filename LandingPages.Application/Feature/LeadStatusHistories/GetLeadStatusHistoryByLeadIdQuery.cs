using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.LeadStatusHistories;

namespace LandingPages.Application.Feature.LeadStatusHistories
{
    public sealed record GetLeadStatusHistoryByLeadIdQuery(Guid LeadId) : IQuery<List<LeadStatusHistoryVm>>;
}
