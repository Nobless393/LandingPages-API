namespace LandingPages.Domain.Entities
{
    public class ProductCampaigns
    {
        public int ProductId { get; set; }
        public int CampaignId { get; set; }

        public virtual Product Product { get; set; }
        public virtual Campaign Campaign { get; set; }
    }
}
