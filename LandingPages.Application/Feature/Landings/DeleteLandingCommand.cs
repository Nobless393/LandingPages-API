using LandingPages.Application.Abstractions.Messaging;

namespace LandingPages.Application.Feature.Landings
{
    public sealed record DeleteLandingCommand(Guid LandingId) : ICommand;
}
