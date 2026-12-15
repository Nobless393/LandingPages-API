using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Common.Constants;

namespace LandingPages.Tests.Unit
{
    internal sealed class FakeCurrentUser(Guid? userId, params string[] roles) : ICurrentUser
    {
        public string? Id => userId?.ToString();
        public Guid? UserId => userId;
        public string? Name => "test";
        public bool IsInRole(string role) => roles.Contains(role);
        public bool IsSupervisor => IsInRole(Roles.Admin) || IsInRole(Roles.Manager);
    }
}
