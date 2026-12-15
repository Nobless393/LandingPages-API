using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Landings;

namespace LandingPages.Application.Feature.Landings
{
    public sealed record GetLandingsByUserIdQuery(Guid UserId) : IQuery<List<LandingProd>>;
}
