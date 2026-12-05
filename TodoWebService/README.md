# TodoWebService

The Minimal API "Todo" tutorial rebuilt with Wolverine.Http endpoints and Marten: list, load, create, update and
delete todo items, publish an event through the transactional outbox when one is created, and start an event
stream from an endpoint. It's the sample behind Wolverine's
[ASP.NET Core integration](https://wolverinefx.io/guide/http/integration.html) page, and the start-stream endpoint
is on [Marten operation side effects](https://wolverinefx.io/guide/durability/marten/operations.html).

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http.Marten (brings WolverineFx.Http, WolverineFx.Marten and Marten) | 7.0.0-rc.5 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.5 |
| Marten (through Wolverine) | 10.0.0-rc.4 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

## Running it

From the repository root, start PostgreSQL:

```bash
docker compose up -d
```

Then:

```bash
cd TodoWebService/TodoWebService
dotnet run
```

The application creates its own `todo_web_service` database and the `todo` schema on startup. It listens on
http://localhost:5197:

```bash
curl http://localhost:5197/                     # Hello.
curl -i -X POST http://localhost:5197/todoitems -H "Content-Type: application/json" -d '{"name":"Walk the dog"}'
curl http://localhost:5197/todoitems
curl -X PUT http://localhost:5197/todoitems/<id> -H "Content-Type: application/json" -d '{"name":"Walk the dog","isComplete":true}'
curl http://localhost:5197/todoitems/complete
curl -i -X POST http://localhost:5197/api/todo-lists -H "Content-Type: application/json" -d '{"title":"Chores"}'
```

The log shows the `TodoCreated` event being handled in the background after each new todo.

## Testing it

```bash
cd TodoWebService
dotnet test --solution TodoWebService.slnx
```

Alba scenarios for every endpoint, against PostgreSQL. Creating a todo runs inside a Wolverine tracked session,
so the test waits for the cascaded `TodoCreated` to be handled and checks it. Each test starts from an empty
database.

## Walkthrough

1. [Program.cs](TodoWebService/Program.cs): Marten with `IntegrateWithWolverine()`, the database created on
   startup, `AutoApplyTransactions()` and durable local queues, then `MapWolverineEndpoints()`.
2. [HelloEndpoint.cs](TodoWebService/HelloEndpoint.cs): the smallest Wolverine.Http endpoint.
3. [Todos/Todo.cs](TodoWebService/Todos/Todo.cs): the `Todo` document, the requests, and the `TodoCreated` handler.
4. [Todos/TodoEndpoints.cs](TodoWebService/Todos/TodoEndpoints.cs): reading with `IQuerySession`, loading one by id
   with `[Entity]` (which writes the 404 for you), creating with a `CreationResponse`, a cascaded event and
   `Storage.Insert()`, and updating with a `Validate` method in front of the endpoint.
5. [TodoLists/TodoList.cs](TodoWebService/TodoLists/TodoList.cs): `MartenOps.StartStream()` returned as a side effect,
   and `[ReadAggregate]` to read the aggregate back.

## What changed from the Wolverine sample

- `Todo.Id` is a `Guid` assigned in the endpoint, so the id is known before the document is stored and can go into
  the `Location` header and the `TodoCreated` event.
- `sample_gettodo` loads the todo with `[Entity]` instead of `IQuerySession.LoadAsync()`.
- `sample_posting_new_todo_with_middleware` no longer injects `IDocumentSession` and `IMessageBus`: it returns the
  response, the `TodoCreated` event (a cascaded message, still sent through the outbox) and `Storage.Insert(todo)`.
- `sample_updatetodoendpoint` was a `LoadAsync` method returning `(Todo?, IResult)` in front of the endpoint; it is
  now `[Entity]` for the 404, a `Validate` method returning `ProblemDetails` for a missing name, and
  `Storage.Update(todo)`. The route is `PUT /todoitems/{id}`, and the old version's bug (it never copied the new
  values onto the todo) is gone. Delete is `DELETE /todoitems/{id}` the same way.
- `TodoList` is an aggregate with a `Create` method, and `GET /api/todo-lists/{id}` reads it back.
- The connection string is `ConnectionStrings:postgres`, for the sample's own `todo_web_service` database, which
  Marten creates (`CreateDatabasesForTenants`); `ApplyAllDatabaseChangesOnStartup()` replaces
  `AddResourceSetupOnStartup()`.

Every docs region is still here: `sample_bootstrapping_wolverine_http`, `sample_hello_world_with_wolverine_http`,
`sample_todo`, `sample_get_to_json`, `sample_gettodo`, `sample_posting_new_todo_with_middleware`,
`sample_updatetodoendpoint`, `sample_using_start_stream_side_effect`, and `sample_testing_hello_world_for_http` in
the tests (the test now uses the shared fixture's `Host` instead of a `_host` field).

## Where it came from

[`src/Samples/TodoWebService`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/TodoWebService) in
JasperFx/wolverine.
