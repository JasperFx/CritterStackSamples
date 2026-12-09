using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Infrastructure;

/// <summary>
/// One of the Event Model's errors: a stable code (<c>room-not-found</c>) and the sentence the model gives it. An
/// HTTP endpoint answers it as a ProblemDetails, whose Detail is the sentence; a message handler throws it.
/// </summary>
public sealed record Refusal(string Code, string Message, int Status = 400)
{
    public ProblemDetails ToProblem() => new()
    {
        Status = Status,
        Title = Code,
        Detail = Message,
        Type = $"https://hotel.example/errors/{Code}"
    };

    /// <summary>The same refusal for an endpoint that decides its answer at runtime, after a request/reply call.</summary>
    public IResult ToResult() => Results.Problem(detail: Message, statusCode: Status, title: Code, type: $"https://hotel.example/errors/{Code}");

    public RefusalException ToException() => new(this);
}

/// <summary>A message handler's refusal: the message is refused, not retried, since trying again cannot change the answer.</summary>
public sealed class RefusalException(Refusal refusal) : Exception(refusal.Message)
{
    public Refusal Refusal { get; } = refusal;
}
