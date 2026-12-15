using LandingPages.Domain.Common.Result;

namespace LandingPages.Contracts.Campaigns.Errors
{
    public class CampaignErrors
    {
        public static Error CampaignAlreadyExist
            => Error.BadRequest("Ya existe una campaña con ese nombre");

        public static Error CampaignNotFound
            => Error.NotFound("Campaña no encontrada.");

        public static Error CampaignInUse
            => Error.Conflict("La campaña tiene landings o leads y no se puede borrar. Desactívala en su lugar.");
    }
}
