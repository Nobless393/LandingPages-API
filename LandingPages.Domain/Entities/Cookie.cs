using LandingPages.Domain.Common.Primitives;

namespace LandingPages.Domain.Entities
{
    public class Cookie : BaseAuditableEntity<Guid>
    {
        public string IpAddress { get; set; }
        public string UserAgent { get; set; }
        public string Browser { get; set; }
        public string Os { get; set; }
        public string Device { get; set; }
        public string Language { get; set; }
        public string? ScreenResolution { get; set; }
        public string? Referer { get; set; }
        public bool Accepted { get; set; }
        public string? SessionId { get; set; }
        public int? TimeOnPage { get; set; }
    }
}
