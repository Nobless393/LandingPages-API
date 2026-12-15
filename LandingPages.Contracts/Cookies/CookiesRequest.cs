namespace LandingPages.Contracts.Cookies
{
    public class CookiesRequest
    {
        public bool Accepted { get; set; }
        public string? ScreenResolution { get; set; }
        public string? Referer { get; set; }
        public string? Browser { get; set; }
        public string? Os { get; set; }
        public string? Device { get; set; }
        public string? SessionId { get; set; }
        public int? TimeOnPage { get; set; }
    }
}
