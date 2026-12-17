using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Infrastructure;

// A refusal as the screens see it: Howard's code as the title, his sentence as the detail.
// Jeremy, round 4: 409 for "already exists", 400 for every other refusal
public static class Refusal
{
    public static ProblemDetails BadRequest(string code, string detail)
        => new() { Title = code, Detail = detail, Status = StatusCodes.Status400BadRequest };

    public static ProblemDetails Conflict(string code, string detail)
        => new() { Title = code, Detail = detail, Status = StatusCodes.Status409Conflict };
}
