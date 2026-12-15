using LandingPages.Api.Extensions;
using LandingPages.Domain.Common.Result;
using Microsoft.AspNetCore.Http;

namespace LandingPages.Tests.Unit
{
    public class ResultTests
    {
        [Fact]
        public void Success_and_failure_states()
        {
            Assert.True(Result.Success().IsSuccess);
            var failure = Result.Failure(Error.NotFound("x"));
            Assert.True(failure.IsFailure);
            Assert.Equal("x", failure.Error.Description);
        }

        [Fact]
        public void Failed_result_does_not_expose_a_value()
        {
            Result<int> result = Error.BadRequest("mal");
            Assert.Throws<InvalidOperationException>(() => result.Value);
        }

        [Fact]
        public void Cannot_build_inconsistent_results()
        {
            Assert.Throws<ArgumentException>(() => new Result(true, Error.BadRequest("x")));
            Assert.Throws<ArgumentException>(() => new Result(false, Error.None));
        }

        [Fact]
        public void Match_calls_the_right_branch()
        {
            Result<int> ok = 5;
            Result<int> ko = Error.NotFound("no");
            Assert.Equal("5", ok.Match(v => v.ToString(), _ => "error"));
            Assert.Equal("error", ko.Match(v => v.ToString(), _ => "error"));
        }
    }

    public class ApiResultsTests
    {
        [Theory]
        [InlineData(ErrorTypeEnum.Validation, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorTypeEnum.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorTypeEnum.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorTypeEnum.Unauthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorTypeEnum.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorTypeEnum.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorTypeEnum.Failure, StatusCodes.Status500InternalServerError)]
        public void Maps_error_types_to_http_status(ErrorTypeEnum type, int expected)
            => Assert.Equal(expected, ApiResults.GetStatusCode(type));

        [Fact]
        public void Problem_cannot_be_built_from_a_success()
            => Assert.Throws<InvalidOperationException>(() => ApiResults.Problem(Result.Success()));
    }
}
