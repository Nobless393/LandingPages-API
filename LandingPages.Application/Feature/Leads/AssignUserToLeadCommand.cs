using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Leads;

namespace LandingPages.Application.Feature.Leads
{
    public sealed record class AssignUserToLeadCommand(AssignUserToLeadRequest Request) : ICommand<string>;
}
