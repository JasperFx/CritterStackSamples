using QuestionBoard;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Board>();

var app = builder.Build();

app.MapPost("/api/users", (Credentials user, Board board) =>
{
    board.Register(user.Name, user.Password);
    return Results.NoContent();
});

app.MapPost("/api/login", (Credentials user, Board board) => refusable(() => board.LogIn(user.Name, user.Password)));

app.MapPost("/api/questions", (AskQuestion question, HttpRequest request, Board board)
    => refusable(() => board.Ask(request.Headers["X-Token"], question)));

app.MapGet("/api/questions/{id:guid}", (Guid id, Board board)
    => board.Find(id) is { } question ? Results.Ok(question) : Results.NotFound());

app.Run();

static IResult refusable<T>(Func<T> action)
{
    try
    {
        return Results.Ok(action());
    }
    catch (RefusedException e)
    {
        return Results.Problem(e.Message, statusCode: StatusCodes.Status400BadRequest);
    }
}

public record Credentials(string Name, string Password);

public partial class Program;
