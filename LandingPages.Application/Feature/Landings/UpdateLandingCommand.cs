using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Landings;

namespace LandingPages.Application.Feature.Landings
{
    public sealed record UpdateLandingCommand(Guid LandingId, LandingRequest landingRequest) : ICommand<LandingResponse>;
}
