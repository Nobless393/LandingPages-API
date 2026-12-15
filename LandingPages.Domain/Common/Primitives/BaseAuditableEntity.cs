namespace LandingPages.Domain.Common.Primitives
{
    public abstract class BaseAuditableEntity<TKey> : BaseEntity<TKey>, IAuditableEntity where TKey : IEquatable<TKey>
    {
        public DateTimeOffset Created { get; set; }

        public string? CreatedBy { get; set; }

        public DateTimeOffset? LastModified { get; set; }

        public string? LastModifiedBy { get; set; }
    }
}
