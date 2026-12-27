using QuestionBoard;

namespace BddToolsToBobcat.Specs.Reqnroll;

/// <summary>
/// What the step classes of one specification share. xUnit creates the specification class for every
/// test, so a field holding one of these starts clean each time: no container, no reset hook.
/// </summary>
public class BoardContext
{
    public BoardContext()
    {
        Board.Register("Marvin", "139139");
        Board.Register("Ford", "1423");
    }

    public Board Board { get; } = new(TimeProvider.System);

    public string? Token { get; set; }

    public Question Question { get; set; } = null!;
}

public class LoginSteps(BoardContext context)
{
    [Given("user {name} is authenticated")]
    public void TheUserIsAuthenticated(string name = "Marvin") => context.Token = context.Board.LogIn(name, "139139");

    [Given("the user is not authenticated")]
    public void TheUserIsNotAuthenticated() => context.Token = null;
}

public class VotingSteps(BoardContext context)
{
    private string? _refusal;

    [Given("there is a question asked by {name} with {votes} votes")]
    public void AQuestionAsked(string name = "Jeltz", int votes = 0)
        => context.Question = context.Board.Add(
            new Question(Guid.NewGuid(), "How to write better BDD scenarios?", "I need help", [], name, DateTimeOffset.UtcNow, votes));

    [Given("another user votes {vote} the question in the meanwhile")]
    public void AnotherUserVotes(Vote vote)
        => context.Board.Vote(context.Board.LogIn("Ford", "1423"), context.Question.Id, vote);

    [When("the user votes {vote} the question")]
    public void TheUserVotes(Vote vote)
    {
        try
        {
            context.Question = context.Board.Vote(context.Token, context.Question.Id, vote);
        }
        catch (RefusedException e)
        {
            _refusal = e.Message;
        }
    }

    [Then("the vote count of the question should be changed to {votes}")]
    public void TheVoteCountIs(int votes) => SpecAssert.Check("votes", context.Question.Votes, votes);

    [Then("the vote should fail with \"{error}\"")]
    public void TheVoteFailsWith(string error) => SpecAssert.Check("error", _refusal, error);
}
