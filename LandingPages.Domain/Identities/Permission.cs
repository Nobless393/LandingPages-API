using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Identities
{
    public class Permission : BaseEntity<int>
    {
        public string Name { get; set; }
        public string Description { get; set; }

        public virtual ICollection<RolePermission> RolePermissions { get; set; }
    }
}
