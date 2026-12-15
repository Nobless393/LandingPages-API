namespace LandingPages.Domain.Common.Result
{
    public enum ErrorTypeEnum
    {
        None = 0,
        Failure = 1,
        Validation = 2,
        NotFound = 3,
        BadRequest = 4,
        Unauthorized = 5,
        Forbidden = 6,
        Conflict = 7,
        InternalServerError = 8
    }
}
