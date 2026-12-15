using FluentValidation;
using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Domain.Common.Result;
using MediatR;

namespace LandingPages.Application.Behaviors
{
    public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseCommand
        where TResponse : Result
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;

        public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        {
            _validators = validators;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            if (!_validators.Any())
                return await next();

            var context = new ValidationContext<TRequest>(request);

            var validationResults = await Task.WhenAll(
                _validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

            var errors = validationResults
                .SelectMany(result => result.Errors)
                .Where(failure => failure is not null)
                .Select(failure => Error.Validation(failure.PropertyName, failure.ErrorMessage))
                .Distinct()
                .ToArray();

            if (errors.Length == 0)
                return await next();

            if (typeof(TResponse) == typeof(Result))
                return (TResponse)(object)ValidationResult.WithErrors(errors);

            var resultType = typeof(TResponse).GetGenericArguments()[0];
            var validationResultType = typeof(ValidationResult<>).MakeGenericType(resultType);
            var withErrorsMethod = validationResultType.GetMethod(nameof(ValidationResult.WithErrors))!;

            return (TResponse)withErrorsMethod.Invoke(null, [errors])!;
        }
    }
}
