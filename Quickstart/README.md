# Quickstart

The smallest useful Wolverine application: two HTTP endpoints that hand a command to a Wolverine message handler,
a handler that returns a "cascaded" event, and a second handler that reacts to that event in the background. There
is no database or broker; the issues and users live in memory. It's the code behind Wolverine's
[Getting Started](https://wolverinefx.io/introduction/getting-started.html) page, and its `Program.cs` also appears on
the [configuration](https://wolverinefx.io/guide/configuration.html),
[command line](https://wolverinefx.io/guide/command-line.html) and
[diagnostics](https://wolverinefx.io/guide/diagnostics.html) pages.

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http (brings WolverineFx) | 7.0.0-rc.6 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

All set in [Directory.Build.props](Directory.Build.props); the target framework is `net10.0`.

## Running it

Nothing to start first: no docker-compose services.

```bash
cd Quickstart/Quickstart
dotnet run
```

It listens on http://localhost:5048 (the OpenAPI document is at `/openapi/v1.json`). Then:

```bash
# Create an issue. Watch the log for the "Sending email" line from the cascaded IssueCreated handler
curl -X POST http://localhost:5048/issues/create -H "Content-Type: application/json" \
  -d '{"originatorId":"3fa85f64-5717-4562-b3fc-2c963f66afa6","title":"Login is broken","description":"Nobody can log in"}'

curl http://localhost:5048/issues   # the issue, with its id
curl http://localhost:5048/users    # two users to assign it to

curl -X POST http://localhost:5048/issues/assign -H "Content-Type: application/json" \
  -d '{"issueId":"<issue id>","assigneeId":"<user id>"}'
```

`dotnet run -- describe` shows what Wolverine found: handlers, endpoints and message routing.

## Testing it

```bash
cd Quickstart
dotnet test --solution Quickstart.slnx
```

The tests post to both endpoints with Alba inside a Wolverine tracked session, so they wait for the cascaded
`IssueCreated` and `IssueAssigned` messages before checking the issue and the email that was "sent". One more calls
`CreateIssueHandler.Handle()` directly, with no host at all.

## Walkthrough

1. [Program.cs](Quickstart/Program.cs): `UseWolverine()`, `AddWolverineHttp()`, and two `MapPostToWolverine<T>()`
   routes that hand the request body straight to the message handler for `T`.
2. [Issues/CreateIssue.cs](Quickstart/Issues/CreateIssue.cs): the `CreateIssue` command, its handler, which returns
   `IssueCreated` as a cascaded message, and the `IssueCreated` handler that sends the email.
3. [Issues/AssignIssue.cs](Quickstart/Issues/AssignIssue.cs): the same pattern again for assigning an issue.
4. [Issues/Issue.cs](Quickstart/Issues/Issue.cs) and [Users/User.cs](Quickstart/Users/User.cs): the data, and
   `[WolverineGet]` endpoints to read it back.
5. [Email/EmailGateway.cs](Quickstart/Email/EmailGateway.cs): a stand in for an email service that only logs.

Handlers are found by naming convention (a class ending in `Handler` with a `Handle` method), and every argument
after the message is a service from the container, so none of them are registered anywhere.

## What changed from the Wolverine sample

- The endpoints were Minimal API lambdas calling `IMessageBus.InvokeAsync()`; they're now Wolverine.Http's
  `MapPostToWolverine<T>()`, which does the same with less overhead. There are also `GET /issues`, `GET /issues/{id}`
  and `GET /users` endpoints so you can see what happened.
- `CreateIssueHandler` is a static class with the repository passed into `Handle()`, rather than a constructor.
- The handlers used `SmtpClient`, which fails without a mail server; they now go through `EmailGateway`.
- `UserRepository` starts with two users, so assigning an issue works.

Every docs region is still here: `sample_quickstart_program`, `sample_quickstart_commands_createissue`,
`sample_quickstart_commands_assignissue`, `sample_quickstart_createissuehandler`,
`sample_quickstart_issuecreatedhandler` and `sample_quickstart_issuerepository`.

## Where it came from

[`src/Samples/Quickstart`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/Quickstart) in
JasperFx/wolverine.
