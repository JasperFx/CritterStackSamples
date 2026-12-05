using Alba;
using ConjoinedMultiTenantedEfCore.Demos;
using ConjoinedMultiTenantedEfCore.Invoicing;
using ConjoinedMultiTenantedEfCore.Tenants;
using Wolverine.Http;
using Wolverine.Tracking;

namespace ConjoinedMultiTenantedEfCore.Tests;

[Collection(nameof(AppCollection))]
public class conjoined_tenancy(AppFixture fixture)
{
    private IAlbaHost Host => fixture.Host;

    // Every test makes its own invoices, with a description nobody else uses
    private readonly string _description = "widgets " + Guid.NewGuid();

    private async Task<(Guid id, ITrackedSession tracked)> CreateInvoice(string tenant, decimal amount)
    {
        IScenarioResult result = null!;
        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            result = await Host.Scenario(x =>
            {
                x.Post.Json(new CreateInvoice(_description, amount)).ToUrl("/invoices");
                x.WithRequestHeader("tenant-id", tenant);
                x.StatusCodeShouldBe(201);
            });
        });

        var created = await result.ReadAsJsonAsync<CreationResponse<InvoiceCreated>>();
        return (created!.Value!.InvoiceId, tracked);
    }

    private async Task<Invoice[]> InvoicesOf(string tenant)
    {
        var all = await Host.GetAsJson<Invoice[]>($"/invoices?tenant={tenant}");
        return all!.Where(x => x.Description == _description).ToArray();
    }

    [Fact]
    public async Task the_tenant_is_stamped_on_insert_and_each_tenant_sees_only_its_own_invoices()
    {
        var (id, _) = await CreateInvoice("acme", 120);

        var acme = await InvoicesOf("acme");
        acme.Single().Id.ShouldBe(id);
        acme.Single().TenantId.ShouldBe("acme");

        // Same table, no Where() clause anywhere, and initech sees nothing
        (await InvoicesOf("initech")).ShouldBeEmpty();
    }

    [Fact]
    public async Task find_by_id_is_tenant_scoped_too()
    {
        var (id, _) = await CreateInvoice("acme", 120);

        (await Host.GetAsJson<Invoice>($"/invoices/{id}?tenant=acme"))!.Id.ShouldBe(id);

        await Host.Scenario(x =>
        {
            x.Get.Url($"/invoices/{id}?tenant=initech");
            x.StatusCodeShouldBe(404);
        });
    }

    [Fact]
    public async Task forgetting_the_tenant_is_a_400_not_a_data_leak()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url("/invoices");
            x.StatusCodeShouldBe(400);
        });
    }

    [Fact]
    public async Task the_cascaded_message_is_handled_for_the_same_tenant()
    {
        var (id, tracked) = await CreateInvoice("initech", 120);

        // The InvoiceCreated message carried the tenant id on its envelope
        var envelope = tracked.Executed.SingleEnvelope<InvoiceCreated>();
        envelope.TenantId.ShouldBe("initech");

        // ...so the handler found the invoice and approved it
        (await InvoicesOf("initech")).Single(x => x.Id == id).Status.ShouldBe(InvoiceStatus.Approved);
    }

    [Fact]
    public async Task a_large_invoice_waits_for_manual_approval()
    {
        var (id, _) = await CreateInvoice("acme", InvoiceCreatedHandler.AutoApprovalLimit + 1);

        (await InvoicesOf("acme")).Single(x => x.Id == id).Status.ShouldBe(InvoiceStatus.Pending);
    }

    [Fact]
    public async Task writing_another_tenants_invoice_is_rejected()
    {
        var (id, _) = await CreateInvoice("acme", 120);

        var result = await Host.Scenario(x =>
        {
            x.Post.Json(new HijackInvoice(id, "hijacked!")).ToUrl("/demos/cross-tenant-write");
            x.WithRequestHeader("tenant-id", "initech");
        });

        var attempt = await result.ReadAsJsonAsync<CrossTenantWriteAttempted>();
        attempt!.Rejected.ShouldBeTrue();
        attempt.EntityTenantId.ShouldBe("acme");
        attempt.ContextTenantId.ShouldBe("initech");

        // Nothing was written
        (await InvoicesOf("acme")).Single().Description.ShouldBe(_description);
    }

    [Fact]
    public async Task the_seeded_tenants_are_in_the_registry()
    {
        var directory = await Host.GetAsJson<TenantDirectory>("/tenants");
        directory!.Active.ShouldContain("acme");
        directory.Active.ShouldContain("initech");
    }

    [Fact]
    public async Task a_tenant_can_be_added_disabled_and_removed()
    {
        var tenant = "globex" + Guid.NewGuid().ToString("N")[..8];

        await Host.Scenario(x => x.Post.Url($"/tenants/{tenant}"));
        (await Host.GetAsJson<TenantDirectory>("/tenants"))!.Active.ShouldContain(tenant);

        await Host.Scenario(x => x.Post.Url($"/tenants/{tenant}/disable"));
        (await Host.GetAsJson<TenantDirectory>("/tenants"))!.Disabled.ShouldContain(tenant);

        await Host.Scenario(x => x.Delete.Url($"/tenants/{tenant}"));
        var directory = await Host.GetAsJson<TenantDirectory>("/tenants");
        directory!.Active.ShouldNotContain(tenant);
        directory.Disabled.ShouldNotContain(tenant);
    }
}
