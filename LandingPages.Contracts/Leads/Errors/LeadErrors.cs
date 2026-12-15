using LandingPages.Domain.Common.Result;

namespace LandingPages.Contracts.Leads.Errors
{
    public class LeadErrors
    {
        public static Error LeadNotFound
            => Error.NotFound("Lead no encontrado");

        public static Error LeadNotAssigned
            => Error.Conflict("El lead no está asignado a ningún usuario");

        public static Error CampaignNotResolved
            => Error.BadRequest("No se pudo identificar la campaña del lead: envía una landing, campaña o producto válidos.");

        public static Error UserNotAssignable
            => Error.BadRequest("El usuario no existe, está inactivo o no pertenece a la campaña del lead.");

        public static Error Forbidden
            => Error.Forbidden("No tienes acceso a este lead.");
    }
}
