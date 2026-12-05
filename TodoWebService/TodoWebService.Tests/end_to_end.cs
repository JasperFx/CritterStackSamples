using Alba;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;
using Wolverine.Tracking;

namespace TodoWebService.Tests;

public class end_to_end(AppFixture fixture) : IntegrationContext(fixture)
{
    #region sample_testing_hello_world_for_http
    [Fact]
    public async Task hello_world()
    {
        var result = await Host.Scenario(x =>
        {
            x.Get.Url("/");
            x.Header("content-type").SingleValueShouldEqual("text/plain");
        });

        var text = await result.ReadAsTextAsync();
        text.ShouldBe("Hello.");
    }

    #endregion

    [Fact]
    public async Task create_and_load()
    {
        IScenarioResult result = null!;

        // Make Wolverine "wait" for all the message activity started
        // by the HTTP request to finish
        var tracked = await Host.ExecuteAndWaitAsync(async () =>
        {
            result = await Host.Scenario(x =>
            {
                x.Post.Json(new CreateTodo("Kadarious Toney")).ToUrl("/todoitems");
                x.StatusCodeShouldBe(201);
            });
        });

        var url = result.Context.Response.Headers.Location.ToString();
        var todo = await Host.GetAsJson<Todo>(url);
        todo!.Name.ShouldBe("Kadarious Toney");

        // The cascaded event went out through the outbox and was handled
        tracked.Executed.SingleMessage<TodoCreated>().Id.ShouldBe(todo.Id);
    }

    [Fact]
    public async Task fetch_empty_collection()
    {
        var todos = await Host.GetAsJson<Todo[]>("/todoitems");
        todos.ShouldBeEmpty();
    }

    [Fact]
    public async Task try_to_load_non_existent_todo()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/todoitems/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }

    [Fact]
    public async Task update_and_list_the_complete_ones()
    {
        var created = await create("Skyy Moore");
        await create("Rashee Rice");

        await Host.Scenario(x =>
        {
            x.Put.Json(new UpdateTodo("Skyy Moore", true)).ToUrl($"/todoitems/{created}");
            x.StatusCodeShouldBe(204);
        });

        var complete = await Host.GetAsJson<Todo[]>("/todoitems/complete");
        complete!.Single().Id.ShouldBe(created);
    }

    [Fact]
    public async Task update_when_the_todo_does_not_exist()
    {
        await Host.Scenario(x =>
        {
            x.Put.Json(new UpdateTodo("Skyy Moore", false)).ToUrl($"/todoitems/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }

    [Fact]
    public async Task update_without_a_name_is_refused()
    {
        var created = await create("Travis Kelce");

        var result = await Host.Scenario(x =>
        {
            x.Put.Json(new UpdateTodo("", true)).ToUrl($"/todoitems/{created}");
            x.StatusCodeShouldBe(400);
        });

        var problems = await result.ReadAsJsonAsync<ProblemDetails>();
        problems!.Detail.ShouldBe("A Todo needs a name");
    }

    [Fact]
    public async Task delete_a_todo()
    {
        var created = await create("Isiah Pacheco");

        await Host.Scenario(x =>
        {
            x.Delete.Url($"/todoitems/{created}");
            x.StatusCodeShouldBe(204);
        });

        await Host.Scenario(x =>
        {
            x.Get.Url($"/todoitems/{created}");
            x.StatusCodeShouldBe(404);
        });
    }

    [Fact]
    public async Task start_a_todo_list_stream()
    {
        var result = await Host.Scenario(x =>
        {
            x.Post.Json(new CreateTodoListRequest("Help me Obi Wan Kenobi!")).ToUrl("/api/todo-lists");
            x.StatusCodeShouldBe(201);
        });

        var response = await result.ReadAsJsonAsync<TodoCreationResponse>();
        result.Context.Response.Headers.Location.ToString().ShouldBe($"/api/todo-lists/{response!.ListId}");

        var list = await Host.GetAsJson<TodoList>($"/api/todo-lists/{response.ListId}");
        list!.Title.ShouldBe("Help me Obi Wan Kenobi!");
    }

    [Fact]
    public async Task post_invalid_json()
    {
        var result = await Host.Scenario(x =>
        {
            x.Post.Json(new { Title = true, PropertyTwo = false }).ToUrl("/api/todo-lists");
            x.StatusCodeShouldBe(400);
        });

        var problemDetails = await result.ReadAsJsonAsync<ProblemDetails>();
        problemDetails!.Title.ShouldBe("Invalid JSON format");
        problemDetails.Status.ShouldBe(400);
    }

    private async Task<Guid> create(string name)
    {
        IScenarioResult result = null!;
        await Host.ExecuteAndWaitAsync(async () =>
        {
            result = await Host.Scenario(x =>
            {
                x.Post.Json(new CreateTodo(name)).ToUrl("/todoitems");
                x.StatusCodeShouldBe(201);
            });
        });

        return (await result.ReadAsJsonAsync<CreationResponse<Guid>>())!.Value;
    }
}
