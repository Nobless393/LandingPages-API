namespace LandingPages.Domain.Common.Result
{
    public record Error
    {
        public static readonly Error None = new(string.Empty);

        public static readonly Error NullValue = new("Error.NullValue", "El valor nulo proporcionado no es válido.");

        public Error(string description)
        {
            Description = description;
            Type = ErrorTypeEnum.Failure;
        }

        public Error(string code, string description)
        {
            Code = code;
            Description = description;
            Type = ErrorTypeEnum.Failure;
        }

        protected Error(string description, ErrorTypeEnum type)
            : this(description)
        {
            Type = type;
        }

        protected Error(string code, string description, ErrorTypeEnum type)
            : this(code, description)
        {
            Type = type;
        }

        public string Code { get; } = string.Empty;

        public string Description { get; }

        public ErrorTypeEnum Type { get; }

        public static Error Validation(string description)
            => new(description, ErrorTypeEnum.Validation);

        public static Error Validation(string code, string description)
            => new(code, description, ErrorTypeEnum.Validation);

        public static Error NotFound(string description)
            => new(description, ErrorTypeEnum.NotFound);

        public static Error BadRequest(string description)
            => new(description, ErrorTypeEnum.BadRequest);

        public static Error Unauthorized(string description)
            => new(description, ErrorTypeEnum.Unauthorized);

        public static Error Forbidden(string description)
            => new(description, ErrorTypeEnum.Forbidden);

        public static Error Conflict(string description)
            => new(description, ErrorTypeEnum.Conflict);

        public static Error Failure(string description)
            => new(description, ErrorTypeEnum.Failure);

        public static Error InternalServerError(string description)
            => new(description, ErrorTypeEnum.InternalServerError);
    }
}
