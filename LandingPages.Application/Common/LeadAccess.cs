using LandingPages.Application.Interfaces;
using LandingPages.Domain.Entities;

namespace LandingPages.Application.Common
{
    /// <summary>
    /// Reglas de acceso a leads: Admin y Manager ven todo;
    /// el resto solo los leads asignados a ellos mismos.
    /// </summary>
    public static class LeadAccess
    {
        public static bool CanAccess(ICurrentUser currentUser, Lead lead)
            => currentUser.IsSupervisor
               || (currentUser.UserId is Guid userId && lead.AssignedTo == userId);

        /// <summary>Un usuario normal solo puede consultar sus propios datos.</summary>
        public static bool CanQueryUser(ICurrentUser currentUser, Guid userId)
            => currentUser.IsSupervisor || currentUser.UserId == userId;
    }
}
