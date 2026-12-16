using Company.SampleService.Domain;
using Company.SampleService.WebApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace Company.SampleService.WebApi.Extensions;

public static class ErrorExtensions
{
    public static IActionResult ToActionResult(this Error error)
    {
        var body = ApiResponse<string>.FromFailure(error.Message);

        return error.Type switch
        {
            ErrorType.NotFound => new NotFoundObjectResult(body),
            ErrorType.Conflict => new ConflictObjectResult(body),
            ErrorType.Validation => new BadRequestObjectResult(body),
            ErrorType.Unavailable => new ObjectResult(body) { StatusCode = StatusCodes.Status503ServiceUnavailable },
            _ => new ObjectResult(body) { StatusCode = StatusCodes.Status500InternalServerError }
        };
    }
}
