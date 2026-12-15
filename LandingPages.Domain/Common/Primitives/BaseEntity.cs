namespace LandingPages.Domain.Common.Primitives
{
    public abstract class BaseEntity<Tkey> : IEntity<Tkey> where Tkey : IEquatable<Tkey>
    {
        public Tkey Id { get; set; } = default!;

        private readonly List<DomainEvent> _domainEvents = new();

        public IReadOnlyCollection<DomainEvent> GetDomainEvents() => _domainEvents.ToList();

        public void Raise(DomainEvent domainEvent)
        {
            _domainEvents.Add(domainEvent);
        }

        public void ClearDomainEvents()
        {
            _domainEvents.Clear();
        }
    }
}
