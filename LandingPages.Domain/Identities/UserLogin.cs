using Microsoft.AspNetCore.Identity;

namespace LandingPages.Domain.Identities
{
    public class UserLogin : IdentityUserLogin<Guid>
    {
        public DateTime LoginDate { get; set; }

        public virtual User User { get; set; }
    }
}
