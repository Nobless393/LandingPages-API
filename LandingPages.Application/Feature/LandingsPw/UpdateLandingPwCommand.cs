using LandingPages.Application.Abstractions.Messaging;

namespace LandingPages.Application.Feature.LandingsPw
{
    public sealed record UpdateLandingPwCommand(Guid LandingId, bool IsVisible) : ICommand;
}
