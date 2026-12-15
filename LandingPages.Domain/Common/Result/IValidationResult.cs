namespace LandingPages.Domain.Common.Result
{
    public interface IValidationResult
    {
        public static readonly Error ValidationError = Error.Validation(
            "Validation.General", "Se produjeron uno o más errores de validación.");

        Error[] Errors { get; }
    }
}
