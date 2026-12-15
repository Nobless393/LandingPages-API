using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Entities
{
    public class Landing : BaseAuditableEntity<Guid>
    {
        public string TemplateName { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        public string? Image { get; set; }
        public bool State { get; set; }
        public bool IsVisible { get; set; }
        public string FormDefinitionJson { get; set; }
        public int CampaignId { get; set; }

        public virtual Campaign Campaign { get; set; }
        public virtual ICollection<Lead> Leads { get; set; }
    }
}
