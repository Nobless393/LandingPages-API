using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Contracts.Cookies;

namespace LandingPages.Application.Feature.Cookies
{
    public sealed record RegisterCookieCommand(CookiesRequest Request, string IpAddress, string UserAgent, string Language) : ICommand<bool>;
}
