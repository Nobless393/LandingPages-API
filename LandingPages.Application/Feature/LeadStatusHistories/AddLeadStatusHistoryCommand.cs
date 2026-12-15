using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.LeadStatusHistories;

namespace LandingPages.Application.Feature.LeadStatusHistories
{
    public sealed record AddLeadStatusHistoryCommand(LeadStatusHistoryRequest Request) : ICommand<int>;
}
