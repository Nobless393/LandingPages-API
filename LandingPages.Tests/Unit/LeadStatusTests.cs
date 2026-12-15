using LandingPages.Domain.Entities;

namespace LandingPages.Tests
{
    public class LeadStatusTests
    {
        [Theory]
        [InlineData(LeadStatus.New, LeadStatus.FollowUp)]
        [InlineData(LeadStatus.Interested, LeadStatus.ProposalSent)]
        [InlineData(LeadStatus.ProposalSent, LeadStatus.Negotiation)]
        [InlineData(LeadStatus.Negotiation, LeadStatus.Won)]
        [InlineData(LeadStatus.ContactAgain, LeadStatus.FollowUp)]
        public void Allows_valid_transitions(int from, int to)
            => Assert.True(LeadStatus.CanTransition(from, to));

        [Theory]
        [InlineData(LeadStatus.FollowUp, LeadStatus.New)]          // nunca se vuelve a "Nuevo"
        [InlineData(LeadStatus.Won, LeadStatus.FollowUp)]          // cerrado ganado no cambia
        [InlineData(LeadStatus.Lost, LeadStatus.ContactAgain)]     // cerrado perdido no cambia
        [InlineData(LeadStatus.ProposalSent, LeadStatus.Interested)]
        [InlineData(LeadStatus.Negotiation, LeadStatus.ProposalSent)]
        [InlineData(LeadStatus.New, LeadStatus.New)]               // mismo estado
        [InlineData(LeadStatus.New, 99)]                           // estado inexistente
        public void Rejects_invalid_transitions(int from, int to)
            => Assert.False(LeadStatus.CanTransition(from, to));

        [Fact]
        public void Contact_again_can_be_used_more_than_once()
        {
            // Antes un lead solo podía pasar una vez por "Contactar nuevamente".
            Assert.True(LeadStatus.CanTransition(LeadStatus.FollowUp, LeadStatus.ContactAgain));
            Assert.True(LeadStatus.CanTransition(LeadStatus.ContactAgain, LeadStatus.FollowUp));
            Assert.True(LeadStatus.CanTransition(LeadStatus.FollowUp, LeadStatus.ContactAgain));
        }
    }
}
