using LandingPages.Domain.Common.Result;

namespace LandingPages.Contracts.LeadStatusHistories.Errors
{
    public class LeadHistoriesErrors
    {
        public static Error InvalidStateTransition
            => Error.BadRequest("Ese cambio de estado no está permitido para el estado actual del lead.");

        public static Error StatusNotFound
            => Error.NotFound("El estado indicado no existe.");
    }
}
