using Alba;
using Bobcat.Engine;
using Microsoft.AspNetCore.Mvc;
using QuestionBoard;

namespace BddToolsToBobcat.Specs.Reqnroll;

/// <summary>Asynchronous steps over HTTP, an object compared with a table row, and "now".</summary>
[BobcatFeature("Asking questions")]
public class AskingQuestionsSpecs(QuestionBoardHost app) : IClassFixture<QuestionBoardHost>
{
    private string? _token;
    private IScenarioResult _response = null!;

    [BobcatSpec(Rule = "Should be able to ask a question")]
    public async Task the_question_is_posted()
    {
        // The application reads the same clock (ShareClock in QuestionBoardHost), so NOW in the table is exact
        BobcatClock.Controllable();

        await TheUserIsAuthenticatedAs("Marvin");
        await TheUserAsks("""
            | Title                              | Body        | Tags         |
            | How to write better BDD scenarios? | I need help | Gherkin, BDD |
            """);
        await TheQuestionIsPostedAs("""
            | Title                              | Body        | Tags         | Votes | AskedBy | AskedAt |
            | How to write better BDD scenarios? | I need help | Gherkin, BDD | 0     | Marvin  | NOW     |
            """);
    }

    [BobcatSpec(Rule = "Only authenticated users can ask questions")]
    public async Task an_anonymous_user_cannot_ask_questions()
    {
        TheUserIsNotAuthenticated();
        await TheUserAsks("""
            | Title                              | Body        |
            | How to write better BDD scenarios? | I need help |
            """);
        await TheAttemptFailsWith("not logged in");
    }

    [BobcatTheory(Rule = "The question title and body are mandatory")]
    [BobcatExamples("""
        | title                              | body        |
        |                                    | I need help |
        | How to write better BDD scenarios? |             |
        """)]
    public async Task cannot_ask_a_question_with_empty_content(string title, string body)
    {
        await TheUserIsAuthenticatedAs("Marvin");
        await TheUserAsks($"""
            | Title   | Body   |
            | {title} | {body} |
            """);
        await TheAttemptFailsWith("Title and Body cannot be empty");
    }

    [Given("user {name} is authenticated")]
    internal async Task TheUserIsAuthenticatedAs(string name)
    {
        await app.Host.Scenario(x =>
        {
            x.Post.Json(new Credentials(name, "secret")).ToUrl("/api/users");
            x.StatusCodeShouldBe(204);
        });
        _token = await app.Host.PostJson(new Credentials(name, "secret"), "/api/login").Receive<string>();
    }

    [Given("the user is not authenticated")]
    internal void TheUserIsNotAuthenticated() => _token = null;

    [When("the user asks a question as")]
    internal async Task TheUserAsks(StepTable question)
        => _response = await app.Host.Scenario(x =>
        {
            x.Post.Json(TableRunner.BuildRows<AskQuestion>(question).Single()).ToUrl("/api/questions");
            if (_token != null) x.WithRequestHeader("X-Token", _token);
            x.IgnoreStatusCode();
        });

    [Then("the question should be posted as")]
    internal async Task TheQuestionIsPostedAs(StepTable expected)
    {
        var posted = await _response.ReadAsJsonAsync<Question>();
        PropertyCells.Verify((await app.Host.GetAsJson<Question>($"/api/questions/{posted!.Id}"))!, expected);
    }

    [Then("the attempt should fail with \"{error}\"")]
    internal async Task TheAttemptFailsWith(string error)
        => SpecAssert.Check("error", (await _response.ReadAsJsonAsync<ProblemDetails>())?.Detail, error);
}
