using MediatR;

namespace LandingPages.Domain.Common.Primitives
{
    public record DomainEvent(Guid Id) : INotification;
}
