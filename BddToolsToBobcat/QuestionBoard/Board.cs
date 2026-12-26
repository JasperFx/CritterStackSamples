using System.Collections.Concurrent;

namespace QuestionBoard;

public record AskQuestion(string? Title, string? Body, string[]? Tags = null);

public record Question(Guid Id, string Title, string Body, string[] Tags, string AskedBy, DateTimeOffset AskedAt, int Votes = 0);

public enum Vote
{
    Down = -1,
    Up = 1
}

/// <summary>The board said no, and why.</summary>
public class RefusedException(string reason) : Exception(reason);

/// <summary>
/// A small question and answer board, all in memory: ask a question, vote for it, and see which
/// questions already asked look like the one being typed.
/// </summary>
public class Board(TimeProvider time)
{
    private static readonly HashSet<string> commonWords = new(StringComparer.OrdinalIgnoreCase)
        { "a", "an", "and", "i", "in", "is", "of", "the", "this", "to", "using", "what", "who" };

    private readonly ConcurrentDictionary<string, string> _passwords = new();
    private readonly ConcurrentDictionary<string, string> _sessions = new();
    private readonly ConcurrentDictionary<Guid, Question> _questions = new();

    public void Register(string name, string password) => _passwords[name] = password;

    /// <returns>A token to send with every later request</returns>
    public string LogIn(string name, string password)
    {
        if (!_passwords.TryGetValue(name, out var expected) || expected != password)
        {
            throw new RefusedException("unknown user name or password");
        }

        var token = Guid.NewGuid().ToString("N");
        _sessions[token] = name;
        return token;
    }

    public Question Ask(string? token, AskQuestion question)
    {
        var user = userFor(token);
        if (string.IsNullOrWhiteSpace(question.Title) || string.IsNullOrWhiteSpace(question.Body))
        {
            throw new RefusedException("Title and Body cannot be empty");
        }

        return Add(new Question(Guid.NewGuid(), question.Title, question.Body, question.Tags ?? [], user, time.GetUtcNow()));
    }

    /// <summary>Puts a question on the board as it is, votes and all.</summary>
    public Question Add(Question question) => _questions[question.Id] = question;

    public Question? Find(Guid id) => _questions.GetValueOrDefault(id);

    public Question Vote(string? token, Guid id, Vote vote)
    {
        var user = userFor(token);
        if (_questions[id].AskedBy == user) throw new RefusedException("cannot vote for your own question");

        return _questions.AddOrUpdate(id,
            _ => throw new KeyNotFoundException(),
            (_, question) => question with { Votes = question.Votes + (int)vote });
    }

    /// <summary>
    /// Questions sharing at least one word with this one in the title, body or tags, the most shared words first.
    /// </summary>
    public IReadOnlyList<Question> SuggestionsFor(string title)
    {
        var asked = wordsIn(title);
        return _questions.Values
            .Select(question => (question, shared: wordsIn([question.Title, question.Body, .. question.Tags]).Count(asked.Contains)))
            .Where(x => x.shared > 0)
            .OrderByDescending(x => x.shared)
            .Select(x => x.question)
            .ToList();
    }

    private string userFor(string? token)
        => token != null && _sessions.TryGetValue(token, out var user) ? user : throw new RefusedException("not logged in");

    private static HashSet<string> wordsIn(params string[] texts)
        => texts.SelectMany(x => x.Split([' ', '?', '.', ',', '!'], StringSplitOptions.RemoveEmptyEntries))
            .Where(x => !commonWords.Contains(x))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
}
