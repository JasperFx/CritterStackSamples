# ConjoinedMultiTenantedEfCore

Wolverine-managed **conjoined EF Core multi-tenancy**: many tenants sharing **one** PostgreSQL database, where every
entity implementing `JasperFx.MultiTenancy.ITenanted` is automatically

* mapped with a `tenant_id` column (plus an index),
* filtered by the current tenant through a global query filter on every query,
* stamped with the ambient tenant id on insert, and
* guarded against cross-tenant updates and deletes (`CrossTenantWriteException`).

It goes with the "Conjoined tenancy" section of
[Multi-Tenancy with EF Core](https://wolverinefx.net/guide/durability/efcore/multi-tenancy.html) and the blog post
on it. It mirrors the scenario in
[Barret Blake's multi-tenancy series](https://barretblake.dev/posts/development/2026/07/multi-tenant-part-1/):
hand-rolled shared-database tenancy in EF Core, with a tenant column on every table, query filters everyone must
remember, and raw partition DDL smuggled into EF migrations. Wolverine automates every one of those.

## Packages

| Package | Version |
|---------|---------|
| WolverineFx.Http, WolverineFx.EntityFrameworkCore, WolverineFx.Postgresql | 7.0.0-rc.6 |
| WolverineFx.RuntimeCompilation | 7.0.0-rc.6 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 |
| Alba (tests) | 9.0.0 |
| xunit.v3 (tests) | 4.0.4 |

Conjoined tenancy builds each tenant's `DbContext` through Wolverine's runtime code generation, so the application
needs **`WolverineFx.RuntimeCompilation`**; without it the host fails at startup. Versions live in
[Directory.Build.props](Directory.Build.props).

## Running it

PostgreSQL from the repository's [docker-compose.yml](../docker-compose.yml):

```bash
docker compose up -d
dotnet run --project ConjoinedMultiTenantedEfCore
```

The application creates the `conjoined_efcore_sample` database, builds the Wolverine and `invoicing` schemas, seeds
two fictional tenants, `acme` and `initech`, in the `wolverine_tenants` registry, and listens on
`http://localhost:5581`. A guided tour with curl:

```bash
# The authoritative tenant registry (wolverine_tenants table)
curl -s http://localhost:5581/tenants

# Create an invoice as acme. The endpoint code never touches TenantId, and small
# invoices get auto-approved by a tenant-scoped message handler
curl -s -X POST http://localhost:5581/invoices \
  -H 'content-type: application/json' -H 'tenant-id: acme' \
  -d '{"description": "widgets", "amount": 120}'

# acme sees its invoice...
curl -s 'http://localhost:5581/invoices?tenant=acme'

# ...initech sees nothing: same table, no Where() clauses anywhere
curl -s 'http://localhost:5581/invoices?tenant=initech'

# Forgetting the tenant entirely is a 400, not a data leak
curl -s http://localhost:5581/invoices

# Try to hijack acme's invoice as initech (use the id from the create call):
# the write is rejected with CrossTenantWriteException before it touches the database
curl -s -X POST http://localhost:5581/demos/cross-tenant-write \
  -H 'content-type: application/json' -H 'tenant-id: initech' \
  -d '{"invoiceId": "<invoice-id>", "newDescription": "hijacked!"}'

# Tenant lifecycle: add, disable (soft), enable, remove (hard)
curl -s -X POST http://localhost:5581/tenants/globex
curl -s -X POST http://localhost:5581/tenants/globex/disable
curl -s -X POST http://localhost:5581/tenants/globex/enable
curl -s -X DELETE http://localhost:5581/tenants/globex
```

## Testing it

```bash
dotnet test --solution ConjoinedMultiTenantedEfCore.slnx
```

Alba scenarios against the same database, each with invoices of its own. They follow the tour: stamping on insert
and each tenant seeing only its own invoices, `FindAsync()` answering 404 for another tenant's id, the 400 for a
missing tenant, the cascaded `InvoiceCreated` carrying the tenant to its handler (inside a tracked session), a large
invoice left pending, the cross-tenant write rejected with nothing written, and the tenant registry.

## Walkthrough

| Concern | File |
|---|---|
| `ITenanted` entity, vanilla `DbContext` | [Invoicing/Invoice.cs](ConjoinedMultiTenantedEfCore/Invoicing/Invoice.cs), [Invoicing/InvoicingDbContext.cs](ConjoinedMultiTenantedEfCore/Invoicing/InvoicingDbContext.cs) |
| Registration and HTTP tenant detection | [Program.cs](ConjoinedMultiTenantedEfCore/Program.cs) |
| Stamp-on-insert, tenant-scoped HTTP queries | [Invoicing/InvoiceEndpoints.cs](ConjoinedMultiTenantedEfCore/Invoicing/InvoiceEndpoints.cs) |
| Tenant-scoped message handler | [Invoicing/InvoiceCreatedHandler.cs](ConjoinedMultiTenantedEfCore/Invoicing/InvoiceCreatedHandler.cs) |
| Cross-tenant write rejection | [Demos/CrossTenantWriteDemo.cs](ConjoinedMultiTenantedEfCore/Demos/CrossTenantWriteDemo.cs) |
| Opt-in per-tenant physical partitioning | the commented option in [Program.cs](ConjoinedMultiTenantedEfCore/Program.cs) |
| The `wolverine_tenants` registry | [Tenants/TenantEndpoints.cs](ConjoinedMultiTenantedEfCore/Tenants/TenantEndpoints.cs) |

### Physical partitioning (optional)

Uncomment `tenancy => tenancy.PartitionPerTenant()` in `Program.cs` and every `ITenanted` table, sagas included,
becomes PostgreSQL LIST-partitioned per tenant, managed by Weasel through the `wolverine_tenant_partitions` control
table. Adding and removing tenants through the `/tenants` endpoints creates and drops the partitions. No partition
DDL in your migrations.

Toggling this on an existing database: a plain table can't be converted to a partitioned one in place. Empty tables
are recreated partitioned at startup; a table with rows makes startup fail with `UnpartitionedTenantTableException`
until you rebuild it through `IConjoinedTenantPartitions<InvoicingDbContext>.RebuildUnpartitionedTablesAsync()` (or
apply the script from `WriteRebuildScriptAsync()`). For this sample, dropping the `invoicing` schema is the quick
route.

## Where it came from

[`src/Samples/ConjoinedMultiTenantedEfCore`](https://github.com/JasperFx/wolverine/tree/main/src/Samples/ConjoinedMultiTenantedEfCore)
in JasperFx/wolverine, where it had no tests. All seven documentation regions are here under the same names and
files. What changed on the way:

- The application is in its own project folder beside a test project, and uses its own database,
  `conjoined_efcore_sample`, which `Program.cs` creates with Weasel's `PostgresqlMigrator.EnsureDatabaseExistsAsync()`
  (Wolverine's resource setup builds tables, not databases).
- `sample_conjoined_tenant_scoped_handler` loads the invoice with `[Entity]` and returns `Storage.Update(invoice)`
  instead of calling `FindAsync()` itself. `[Entity]` loads through the same tenant-pinned `DbContext`, so the point
  of the region is unchanged.
- The OpenAPI registration is gone.
