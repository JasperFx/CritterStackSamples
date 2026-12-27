using QuestionBoard;

namespace BddToolsToBobcat.Specs.Reqnroll;

/// <summary>A <c>DataTable</c> into objects, a set compared with a table, and order when order matters.</summary>
[BobcatFeature("Question suggestions")]
public class SuggestionSpecs
{
    private readonly Board _board = new(TimeProvider.System);
    private IReadOnlyList<Question> _suggestions = [];

    [BobcatTheory(Rule = "Questions with at least one common word are suggested, excluding common English words")]
    [BobcatExample("another question contains the same word", "Best Reqnroll practices")]
    [BobcatExample("word match is case insensitive", "Best REQNROLL practices")]
    [BobcatExample("word 'is' is ignored", "Is this the best Reqnroll practice")]
    public async Task there_is_a_question_with_words_in_common(string title)
    {
        await TheQuestionsAsked("""
            | title             |
            | What is Reqnroll? |
            | What is Cucumber? |
            """);
        TheUserStartsAsking(title);
        TheSuggestionsAre("""
            | Title             |
            | What is Reqnroll? |
            """);
    }

    [BobcatSpec(Rule = "Words are matched in title, body and tags")]
    public async Task the_same_word_is_in_different_fields()
    {
        await TheQuestionsAsked("""
            | title             | body               | tags     |
            | What is Reqnroll? | Body 1             |          |
            | Question 2        | I'm using Reqnroll |          |
            | Question 3        | I'm using Reqnroll | Reqnroll |
            """);
        TheUserStartsAsking("Best Reqnroll practices");
        TheSuggestionsAre("""
            | Title             |
            | What is Reqnroll? |
            | Question 2        |
            | Question 3        |
            """);
    }

    [BobcatSpec(Rule = "Suggestions with more common words are earlier in the list")]
    public async Task there_are_questions_with_several_common_words()
    {
        await TheQuestionsAsked("""
            | title                                 |
            | What is Reqnroll?                     |
            | Who is the best Reqnroll contributor? |
            """);
        TheUserStartsAsking("Best Reqnroll practices");
        TheSuggestionsInOrderAre("""
            | Title                                 |
            | Who is the best Reqnroll contributor? |
            | What is Reqnroll?                     |
            """);
    }

    [Given("there are questions asked as")]
    internal Task TheQuestionsAsked(StepTable questions) => TableRunner.Run(this, nameof(asked), questions);

    [When("the user starts asking \"{title}\"")]
    internal void TheUserStartsAsking(string title) => _suggestions = _board.SuggestionsFor(title);

    [Then("the suggestions should be")]
    internal void TheSuggestionsAre(StepTable expected) => SetVerificationComparer.Verify(_suggestions, expected);

    [Then("the suggestions should be, in this order")]
    internal void TheSuggestionsInOrderAre(StepTable expected)
        => SetVerificationComparer.Verify(_suggestions, expected, ordered: true);

    private void asked(string title, string body = "", string[]? tags = null)
        => _board.Add(new Question(Guid.NewGuid(), title, body, tags ?? [], "Jeltz", DateTimeOffset.UtcNow));
}
