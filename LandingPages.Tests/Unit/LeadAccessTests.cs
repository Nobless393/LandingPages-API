using LandingPages.Application.Common;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Domain.Entities;

namespace LandingPages.Tests.Unit
{
    public class LeadAccessTests
    {
        private static readonly Guid AgentId = Guid.NewGuid();
        private static readonly Guid OtherId = Guid.NewGuid();

        [Theory]
        [InlineData(Roles.Admin)]
        [InlineData(Roles.Manager)]
        public void Supervisors_can_access_any_lead(string role)
        {
            var user = new FakeCurrentUser(Guid.NewGuid(), role);
            Assert.True(LeadAccess.CanAccess(user, new Lead { AssignedTo = OtherId }));
            Assert.True(LeadAccess.CanAccess(user, new Lead { AssignedTo = null }));
            Assert.True(LeadAccess.CanQueryUser(user, OtherId));
        }

        [Theory]
        [InlineData(Roles.Agent)]
        [InlineData(Roles.Designer)]
        public void Other_roles_only_access_their_own_leads(string role)
        {
            var user = new FakeCurrentUser(AgentId, role);
            Assert.True(LeadAccess.CanAccess(user, new Lead { AssignedTo = AgentId }));
            Assert.False(LeadAccess.CanAccess(user, new Lead { AssignedTo = OtherId }));
            Assert.False(LeadAccess.CanAccess(user, new Lead { AssignedTo = null }));
            Assert.True(LeadAccess.CanQueryUser(user, AgentId));
            Assert.False(LeadAccess.CanQueryUser(user, OtherId));
        }

        [Fact]
        public void Anonymous_user_cannot_access_leads()
        {
            var user = new FakeCurrentUser(null);
            Assert.False(LeadAccess.CanAccess(user, new Lead { AssignedTo = null }));
            Assert.False(LeadAccess.CanQueryUser(user, OtherId));
        }
    }
}
