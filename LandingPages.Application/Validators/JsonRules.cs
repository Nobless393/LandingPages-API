using FluentValidation;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LandingPages.Application.Validators
{
    internal static class JsonRules
    {
        public static IRuleBuilderOptions<T, string?> MustBeJsonObject<T>(this IRuleBuilder<T, string?> rule)
            => rule.Must(IsJsonObject).WithMessage("'{PropertyName}' debe ser un objeto JSON válido.");

        private static bool IsJsonObject(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            try
            {
                return JToken.Parse(value) is JObject;
            }
            catch (JsonReaderException)
            {
                return false;
            }
        }
    }
}
