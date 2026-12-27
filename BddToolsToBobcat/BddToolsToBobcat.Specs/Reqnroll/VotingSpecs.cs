using QuestionBoard;

namespace BddToolsToBobcat.Specs.Reqnroll;

/// <summary>
/// Step classes sharing one scenario's state, a clean start for every scenario, rules and a tag.
/// </summary>
[BobcatFeature("Voting for questions")]
[Trait("Tag", "voting")]
public class VotingSpecs
{
    private readonly LoginSteps _login;
    private readonly VotingSteps _voting;

    public VotingSpecs()
    {
        var context = new BoardContext();
        _login = new LoginSteps(context);
        _voting = new VotingSteps(context);
    }

    [BobcatSpec(Rule = "Users can vote up and down questions")]
    public void the_user_votes_up_a_question()
    {
        _voting.AQuestionAsked(votes: 2);
        _login.TheUserIsAuthenticated();
        _voting.TheUserVotes(Vote.Up);
        _voting.TheVoteCountIs(3);
    }

    [BobcatSpec(Rule = "Only authenticated users can vote")]
    public void an_anonymous_user_cannot_vote()
    {
        _voting.AQuestionAsked();
        _login.TheUserIsNotAuthenticated();
        _voting.TheUserVotes(Vote.Up);
        _voting.TheVoteFailsWith("not logged in");
    }

    [BobcatSpec(Rule = "Users cannot vote for their own question")]
    public void a_user_cannot_vote_for_their_own_question()
    {
        _voting.AQuestionAsked(name: "Marvin");
        _login.TheUserIsAuthenticated("Marvin");
        _voting.TheUserVotes(Vote.Up);
        _voting.TheVoteFailsWith("cannot vote for your own question");
    }

    [BobcatSpec(Rule = "Multiple users can vote for the same question")]
    public void another_user_votes_at_the_same_time()
    {
        _voting.AQuestionAsked(votes: 3);
        _login.TheUserIsAuthenticated();
        _voting.AnotherUserVotes(Vote.Up);
        _voting.TheUserVotes(Vote.Up);
        _voting.TheVoteCountIs(5);
    }
}
