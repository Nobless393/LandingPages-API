using LandingPages.Domain.Common.Result;
using MediatR;

namespace LandingPages.Application.Abstractions.Messaging
{
    public interface IQuery<TResponse> : IRequest<Result<TResponse>>
    {
    }
}
