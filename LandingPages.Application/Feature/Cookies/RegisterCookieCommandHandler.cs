using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;

namespace LandingPages.Application.Feature.Cookies
{
    public class RegisterCookieCommandHandler : ICommandHandler<RegisterCookieCommand, bool>
    {
        private readonly ICookieRepository _cookieRepository;
        private readonly IUnitOfWork _unitOfWork;

        public RegisterCookieCommandHandler(ICookieRepository cookieRepository, IUnitOfWork unitOfWork)
        {
            _cookieRepository = cookieRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<bool>> Handle(RegisterCookieCommand request, CancellationToken cancellationToken)
        {
            var cookie = new Cookie
            {
                IpAddress = string.IsNullOrWhiteSpace(request.IpAddress) ? "0.0.0.0" : request.IpAddress,
                UserAgent = request.UserAgent,
                Browser = request.Request.Browser ?? string.Empty,
                Os = request.Request.Os ?? string.Empty,
                Device = request.Request.Device ?? string.Empty,
                Language = request.Language,
                ScreenResolution = request.Request.ScreenResolution,
                Referer = request.Request.Referer,
                Accepted = request.Request.Accepted,
                SessionId = request.Request.SessionId,
                TimeOnPage = request.Request.TimeOnPage,
                Created = DateTimeOffset.UtcNow
            };

            _cookieRepository.AddEntity(cookie);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(true);
        }
    }
}
