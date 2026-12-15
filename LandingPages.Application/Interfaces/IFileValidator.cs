using LandingPages.Domain.Common.Result;
using Microsoft.AspNetCore.Http;

namespace LandingPages.Application.Interfaces
{
    public interface IFileValidator
    {
        Result ValidateImage(IFormFile? formFile);
    }
}
