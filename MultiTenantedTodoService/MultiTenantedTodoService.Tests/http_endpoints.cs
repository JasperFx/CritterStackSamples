using Alba;
using Wolverine.Http;

namespace MultiTenantedTodoService.Tests;

public class http_endpoints(AppFixture fixture) : IntegrationContext(fixture)
{
    [Fact]
    public async Task create_and_load_in_one_tenant()
    {
        var result = await Host.Scenario(x =>
        {
            x.Post.Json(new CreateTodo("Kadarious Toney")).ToUrl("/todoitems/tenant1");
            x.StatusCodeShouldBe(201);
        });

        var url = result.Context.Response.Headers.Location.ToString();
        var todo = await Host.GetAsJson<Todo>(url);
        todo!.Name.ShouldBe("Kadarious Toney");

        // It's in tenant1's database, and nowhere else
        (await TodosFor("tenant1")).Single().Id.ShouldBe(todo.Id);
        (await TodosFor("tenant2")).ShouldBeEmpty();
    }

    [Fact]
    public async Task a_todo_from_another_tenant_is_a_404()
    {
        var created = await create("tenant1", "Patrick Mahomes");

        await Host.Scenario(x =>
        {
            x.Get.Url($"/todoitems/tenant2/{created}");
            x.StatusCodeShouldBe(404);
        });
    }

    [Fact]
    public async Task fetch_empty_collection()
    {
        await create("tenant1", "Not in tenant2");

        var todos = await Host.GetAsJson<Todo[]>("/todoitems/tenant2");
        todos.ShouldBeEmpty();
    }

    [Fact]
    public async Task try_to_load_non_existent_todo()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/todoitems/tenant2/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }

    [Fact]
    public async Task delete_with_the_shorthand_endpoint()
    {
        var created = await create("tenant2", "Chris Jones");

        await Host.Scenario(x =>
        {
            x.Delete.Url($"/todoitems/tenant2/{created}");
            x.StatusCodeShouldBe(204);
        });

        (await TodosFor("tenant2")).ShouldBeEmpty();
    }

    [Fact]
    public async Task delete_with_the_longhand_endpoint()
    {
        var created = await create("tenant3", "Nick Bolton");

        await Host.Scenario(x =>
        {
            x.Delete.Url($"/todoitems/tenant3/{created}/longhand");
            x.StatusCodeShouldBe(204);
        });

        (await TodosFor("tenant3")).ShouldBeEmpty();
    }

    private async Task<Guid> create(string tenant, string name)
    {
        var result = await Host.Scenario(x =>
        {
            x.Post.Json(new CreateTodo(name)).ToUrl($"/todoitems/{tenant}");
            x.StatusCodeShouldBe(201);
        });

        return (await result.ReadAsJsonAsync<CreationResponse<TodoCreated>>())!.Value.Id;
    }
}
