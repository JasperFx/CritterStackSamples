namespace TodoWebService;

#region sample_todo
public class Todo
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public bool IsComplete { get; set; }
}

#endregion

public record CreateTodo(string Name);

public record UpdateTodo(string Name, bool IsComplete);

public record TodoCreated(Guid Id);

public static class TodoCreatedHandler
{
    // Do something in the background, like assign it to someone,
    // send out emails or texts, alerts, whatever
    public static void Handle(TodoCreated created, ILogger logger)
    {
        logger.LogInformation("Got a new TodoCreated event for {Id}", created.Id);
    }
}
