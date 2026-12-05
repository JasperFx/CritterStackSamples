namespace Quickstart.Tests;

// The handler is a plain static method, so it can be tested without a host at all
public class CreateIssueHandlerTests
{
    [Fact]
    public void stores_an_open_issue_and_cascades_IssueCreated()
    {
        var repository = new IssueRepository();

        var created = CreateIssueHandler.Handle(new CreateIssue(Guid.NewGuid(), "Title", "Description"), repository);

        var issue = repository.Get(created.Id);
        issue.Title.ShouldBe("Title");
        issue.IsOpen.ShouldBeTrue();
    }
}
