using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Identities
{
    public class RolePermission : BaseEntity<int>
    {
        public Guid RoleId { get; set; }
        public int PermissionId { get; set; }
        public int ModuleId { get; set; }
        public bool State { get; set; }

        public virtual Role Role { get; set; }
        public virtual Permission Permission { get; set; }
        public virtual Module Module { get; set; }
    }
}
