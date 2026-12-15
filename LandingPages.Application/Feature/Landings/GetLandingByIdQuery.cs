using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Landings;

namespace LandingPages.Application.Feature.Landings
{
    public sealed record GetLandingByIdQuery(Guid LandingId) : IQuery<LandingProd>;
}
