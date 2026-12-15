using LandingPages.Domain.Common.Result;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Extensions;

public static class ApiResults
{
    public static IResult Problem(Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Result is successful");
        }

        return result switch
        {
            IValidationResult validationResult =>
            CreateValidationProblem(validationResult, result),
            _ => Results.Problem(
                statusCode: GetStatusCode(result.Error.Type),
                title: GetTitle(result.Error.Type),
                type: GetType(result.Error.Type),
                detail: result.Error.Description)
        };
    }

    public static IResult CreateValidationProblem(IValidationResult validationResult, Result result)
        => Results.Problem(
            CreateValidationProblemDetails(
                "Validation Error", StatusCodes.Status400BadRequest,
                result.Error,
                validationResult.Errors));

    private static ProblemDetails CreateValidationProblemDetails(
        string title,
        int status,
        Error error,
        Error[]? errors = null)
       => new()
       {
           Title = title,
           Type = GetType(ErrorTypeEnum.Validation),
           Detail = error.Description,
           Status = status,
           Extensions =
           {
               {
                   nameof(errors),
                   errors?.GroupBy(e => e.Code)
                          .ToDictionary(groupByProperty => groupByProperty.Key,
                                        values => values.Select(x => x.Description).ToArray())
               }
           }
       };

    public static int GetStatusCode(ErrorTypeEnum errorType) =>
        errorType switch
        {
            ErrorTypeEnum.Validation => StatusCodes.Status400BadRequest,
            ErrorTypeEnum.NotFound => StatusCodes.Status404NotFound,
            ErrorTypeEnum.BadRequest => StatusCodes.Status400BadRequest,
            ErrorTypeEnum.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorTypeEnum.Forbidden => StatusCodes.Status403Forbidden,
            ErrorTypeEnum.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

    private static string GetTitle(ErrorTypeEnum errorType) =>
        errorType switch
        {
            ErrorTypeEnum.Validation => "Error de validación",
            ErrorTypeEnum.NotFound => "Recurso no encontrado",
            ErrorTypeEnum.BadRequest => "Solicitud inválida",
            ErrorTypeEnum.Unauthorized => "No autorizado",
            ErrorTypeEnum.Forbidden => "Prohibido",
            ErrorTypeEnum.Conflict => "Conflicto",
            _ => "Error interno del servidor",
        };

    private static string GetType(ErrorTypeEnum errorType) =>
        errorType switch
        {
            ErrorTypeEnum.BadRequest => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
            ErrorTypeEnum.Validation => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
            ErrorTypeEnum.NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
            ErrorTypeEnum.Unauthorized => "https://tools.ietf.org/html/rfc7235#section-3.1",
            ErrorTypeEnum.Forbidden => "https://tools.ietf.org/html/rfc7231#section-6.5.3",
            ErrorTypeEnum.Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
            _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
        };
}
