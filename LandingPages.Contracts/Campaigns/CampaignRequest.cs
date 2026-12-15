namespace LandingPages.Contracts.Campaigns
{
    public class CampaignRequest
    {
        public string Name { get; set; }
        public bool IsActive { get; set; }
        public int ProductId { get; set; }

        public CampaignRequest(string name, bool isActive, int productId)
        {
            Name = name;
            IsActive = isActive;
            ProductId = productId;
        }
    }
}
