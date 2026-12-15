using System.Security.Claims;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Common.Constants;
using Microsoft.AspNetCore.Http;

namespace LandingPages.Persistence.Services.UserRoleManagement
{
    public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

        public string? Id => Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        public Guid? UserId => Guid.TryParse(Id, out var id) ? id : null;

        public string? Name => Principal?.FindFirstValue(ClaimTypes.Name);

        public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

        public bool IsSupervisor => IsInRole(Roles.Admin) || IsInRole(Roles.Manager);
    }
}
