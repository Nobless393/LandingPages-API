namespace LandingPages.Domain.Entities
{
    /// <summary>
    /// Estados de gestión de un lead (tabla ManagementLeads). Los ids se crean con el seeder.
    /// </summary>
    public static class LeadStatus
    {
        public const int New = 1;
        public const int FollowUp = 2;
        public const int Interested = 3;
        public const int ProposalSent = 4;
        public const int Negotiation = 5;
        public const int Won = 6;
        public const int Lost = 7;
        public const int ContactAgain = 8;

        public static readonly IReadOnlyDictionary<int, string> Names = new Dictionary<int, string>
        {
            [New] = "Nuevo",
            [FollowUp] = "En seguimiento",
            [Interested] = "Interesado",
            [ProposalSent] = "Propuesta enviada",
            [Negotiation] = "Negociación",
            [Won] = "Cerrado - ganado",
            [Lost] = "Cerrado - perdido",
            [ContactAgain] = "Contactar nuevamente"
        };

        public static bool Exists(int status) => Names.ContainsKey(status);

        public static bool IsClosed(int status) => status is Won or Lost;

        /// <summary>
        /// Reglas de transición. Un lead cerrado (ganado o perdido) ya no cambia,
        /// y ningún lead vuelve a "Nuevo".
        /// </summary>
        public static bool CanTransition(int current, int next)
        {
            if (!Exists(current) || !Exists(next) || current == next)
                return false;

            if (IsClosed(current) || next == New)
                return false;

            return current switch
            {
                New or FollowUp or Interested or ContactAgain => true,
                ProposalSent => next is Negotiation or Won or Lost or ContactAgain,
                Negotiation => next is Won or Lost or ContactAgain,
                _ => false
            };
        }
    }
}
