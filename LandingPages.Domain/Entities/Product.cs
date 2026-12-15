using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Entities
{
    public class Product : BaseEntity<int>
    {
        public string Name { get; set; }

        public virtual ICollection<ProductCampaigns> ProductCampaigns { get; set; }
    }
}
