using Microsoft.AspNetCore.Http;

namespace LandingPages.Contracts.Landings
{
    public class LandingRequest
    {
        public string TemplateName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public IFormFile? Image { get; set; }
        public string FormDefinitionJson { get; set; }
        public bool State { get; set; }
        public int CampaignId { get; set; }

        public LandingRequest() { }
    }
}
