using FluentValidation;
using GreeterWithGrpcErrors.Messages;

namespace GreeterWithGrpcErrors.Server;

// The validator lives beside its handler, in the server. Wolverine.FluentValidation finds it by scanning the
// application assembly and runs it as middleware before the handler; a failure throws ValidationException,
// which UseFluentValidationGrpcErrorDetails() turns into a google.rpc.BadRequest
public class GreetRequestValidator : AbstractValidator<GreetRequest>
{
    public GreetRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required");
        RuleFor(x => x.Age).GreaterThan(0).WithMessage("Age must be positive");
    }
}

public static class GreetHandler
{
    // Only ever sees a valid request
    public static GreetReply Handle(GreetRequest request)
        => new() { Message = $"Hello, {request.Name}" };
}
