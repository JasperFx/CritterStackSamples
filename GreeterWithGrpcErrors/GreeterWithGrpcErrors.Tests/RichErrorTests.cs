using Google.Rpc;
using GreeterWithGrpcErrors.Messages;
using Grpc.Core;
using ProtoBuf.Grpc.Client;

namespace GreeterWithGrpcErrors.Tests;

[Collection(nameof(AppCollection))]
public class RichErrorTests(AppFixture fixture)
{
    private readonly IGreeterService _greeter = fixture.Channel.CreateGrpcService<IGreeterService>();

    [Fact]
    public async Task a_valid_request_gets_through_validation()
    {
        var reply = await _greeter.Greet(new GreetRequest { Name = "Erik", Age = 30 });

        reply.Message.ShouldBe("Hello, Erik");
    }

    [Fact]
    public async Task a_validation_failure_comes_back_as_bad_request_with_a_violation_per_field()
    {
        var ex = await Should.ThrowAsync<RpcException>(() =>
            _greeter.Greet(new GreetRequest { Name = "", Age = -1 }));

        ex.StatusCode.ShouldBe(StatusCode.InvalidArgument);

        var status = ex.GetRpcStatus().ShouldNotBeNull();
        ((Code)status.Code).ShouldBe(Code.InvalidArgument);

        var badRequest = status.GetDetail<BadRequest>().ShouldNotBeNull();
        badRequest.FieldViolations
            .Select(x => (x.Field, x.Description))
            .ShouldBe([("Name", "Name is required"), ("Age", "Age must be positive")], ignoreOrder: true);
    }

    [Fact]
    public async Task a_partly_invalid_request_names_only_the_failing_field()
    {
        var ex = await Should.ThrowAsync<RpcException>(() =>
            _greeter.Greet(new GreetRequest { Name = "Erik", Age = 0 }));

        var badRequest = ex.GetRpcStatus()!.GetDetail<BadRequest>().ShouldNotBeNull();
        badRequest.FieldViolations.Single().Field.ShouldBe("Age");
    }

    [Fact]
    public async Task an_allowed_farewell_succeeds()
    {
        var reply = await _greeter.Farewell(new FarewellRequest { Name = "Erik" });

        reply.Message.ShouldBe("Goodbye, Erik");
    }

    [Fact]
    public async Task a_domain_exception_comes_back_as_a_precondition_failure()
    {
        var ex = await Should.ThrowAsync<RpcException>(() =>
            _greeter.Farewell(new FarewellRequest { Name = "voldemort" }));

        ex.StatusCode.ShouldBe(StatusCode.FailedPrecondition);

        var status = ex.GetRpcStatus().ShouldNotBeNull();
        var failure = status.GetDetail<PreconditionFailure>().ShouldNotBeNull();

        var violation = failure.Violations.Single();
        violation.Type.ShouldBe("policy.banned_name");
        violation.Subject.ShouldBe("voldemort");
        violation.Description.ShouldBe("name is on the banned list");
    }
}
