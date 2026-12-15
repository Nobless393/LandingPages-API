namespace LandingPages.Domain.Common.Primitives
{
    public interface IEntity<Tkey> where Tkey : IEquatable<Tkey>
    {
        Tkey Id { get; set; }

        IReadOnlyCollection<DomainEvent> GetDomainEvents();

        void ClearDomainEvents();

        void Raise(DomainEvent domainEvent);
    }
}
