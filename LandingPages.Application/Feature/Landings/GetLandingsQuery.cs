using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Landings;

namespace LandingPages.Application.Feature.Landings
{
    public sealed record GetLandingsQuery : IQuery<List<LandingProd>>;
}
