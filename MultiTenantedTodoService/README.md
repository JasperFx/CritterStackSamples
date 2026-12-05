# MultiTenantedTodoService

A todo service where every tenant has its own PostgreSQL database. Marten is configured for a database per tenant,
Wolverine.Http reads the tenant id from a `{tenant}` route argument, and from there every Marten session,
transaction and outgoing message is for that tenant. The same commands are also handled as messages, invoked or
published for a tenant with `IMessageBus`. It's the sample behind
[Multi-Tenancy and Marten](https://wolverinefx.io/guide/durability/marten/multi-tenancy.html),
[Multi-Tenancy with Wolverine.HTTP](https://wolverinefx.io/guide/http/multi-tenancy.html) and
[Multi-Tenancy with Wolverine](https://wolverinefx.io/guide/handlers/multi-tenancy.html).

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
cd MultiTenantedTodoService/MultiTenantedTodoService
dotnet run
```

On startup it creates four databases: `multi_tenanted_todo`, Wolverine's main database for its tenant neutral tables,
and `multi_tenanted_todo_tenant1` to `_tenant3`, one per tenant. The connection strings are in
[appsettings.json](MultiTenantedTodoService/appsettings.json), named after the tenant. It listens on
http://localhost:5198:

```bash
curl -i -X POST http://localhost:5198/todoitems/tenant1 -H "Content-Type: application/json" -d '{"name":"Walk the dog"}'
curl http://localhost:5198/todoitems/tenant1     # the new todo
curl http://localhost:5198/todoitems/tenant2     # [] -- a different database
curl -i -X DELETE http://localhost:5198/todoitems/tenant1/<id>
```

## Testing it

```bash
cd MultiTenantedTodoService
dotnet test --solution MultiTenantedTodoService.slnx
```

The Alba tests check that a todo created for one tenant is in that tenant's database only, that another tenant gets
a 404 for it, and that both delete endpoints work. Two more run the `sample_invoking_by_tenant` and
`sample_publish_by_tenant` snippets inside a tracked session and check which database each todo landed in, and that
the cascaded `TodoCreated` carried the tenant id along. Each test starts by deleting every todo in every tenant.

## Walkthrough

1. [Program.cs](MultiTenantedTodoService/Program.cs): `MultiTenantedDatabases()` with one database per tenant,
   `IntegrateWithWolverine(x => x.MainDatabaseConnectionString = ...)`, `AddResourceSetupOnStartup()` so Wolverine's
   message tables are in every database up front, and `opts.TenantId.IsRouteArgumentNamed("tenant")` with
   `AssertExists()` on the Wolverine.Http side.
2. [Todos/TodoEndpoints.cs](MultiTenantedTodoService/Todos/TodoEndpoints.cs): the endpoints. None of them does
   anything about tenancy itself; the session or `[Entity]` load is already for the detected tenant. The two delete
   endpoints show handing off to a message handler with `InvokeForTenantAsync()` against doing the work in the
   endpoint, which is what we'd recommend.
3. [Todos/Todo.cs](MultiTenantedTodoService/Todos/Todo.cs): the `Todo` document and the message handlers for
   `CreateTodo`, `DeleteTodo` and `TodoCreated`.
4. [CreateDatabases.cs](MultiTenantedTodoService/CreateDatabases.cs): creates the databases on startup (see below).

## Creating the databases

`CreateDatabasesForTenants()` in Program.cs is how Marten should create the tenant databases, and it's what you'd
write. It isn't enough here, for two reasons, so [CreateDatabases.cs](MultiTenantedTodoService/CreateDatabases.cs)
creates them first:

- Wolverine's main database isn't a Marten tenant, so nothing in Marten creates it.
- `AddResourceSetupOnStartup()` runs before Marten creates any database, and fails on a cold start with
  `3D000: database "..." does not exist`. That's [JasperFx/marten#6229](https://github.com/JasperFx/marten/issues/6229).

## What changed from the Wolverine sample

- `Todo.Id` is a `Guid` assigned in code, so the id is known before the document is stored.
- The tenant connection strings come from configuration instead of being written into Program.cs, and the databases
  are created on startup instead of in the test setup.
- `sample_calling_invoke_for_tenant_async_with_expected_result` returns `Storage.Insert(todo)` beside the
  `CreationResponse` instead of calling `IDocumentSession.Store()`.
- In `sample_invoke_for_tenant`, the routes are `DELETE /todoitems/{tenant}/{id}` and `.../{id}/longhand`, with the id
  in the route instead of a `DeleteTodo` body, and the short version is `[Entity] Todo` plus `Storage.Delete(todo)`.
- There is now a `CreateTodo` message handler, so `sample_invoking_by_tenant` and `sample_publish_by_tenant` (which
  were never called before) run in the tests.
- The old tests' JWT security stub is gone; nothing in the service uses authentication.

Every docs region is still here: `sample_configuring_wolverine_for_marten_multi_tenancy`,
`sample_add_resource_setup_on_startup`, `sample_wolverine_setup_for_marten_multitenancy`,
`sample_configuring_tenant_id_detection_for_todo_service` (Program.cs), `sample_get_all_todos`, `sample_invoke_for_tenant`,
`sample_calling_invoke_for_tenant_async_with_expected_result` (TodoEndpoints.cs), and `sample_invoking_by_tenant`,
`sample_publish_by_tenant` (the tests).

## Where it came from

[`src/Samples/MultiTenantedTodoService`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/MultiTenantedTodoService)
in JasperFx/wolverine.
