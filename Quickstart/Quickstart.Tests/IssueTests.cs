using Alba;
using Wolverine.Tracking;

namespace Quickstart.Tests;

public class IssueTests(AppFixture fixture) : IntegrationContext(fixture)
{
    [Fact]
    public async Task creating_an_issue_stores_it_and_emails_triage()
    {
        var originator = Guid.NewGuid();

        // Wait for the HTTP request *and* the IssueCreated message it cascaded
        var tracked = await Host.ExecuteAndWaitAsync(() => Host.Scenario(x =>
        {
            x.Post.Json(new CreateIssue(originator, "Login is broken", "Nobody can log in")).ToUrl("/issues/create");
            x.StatusCodeShouldBeOk();
        }));

        var created = tracked.Executed.SingleMessage<IssueCreated>();

        var issue = await Host.GetAsJson<Issue>($"/issues/{created.Id}");
        issue!.Title.ShouldBe("Login is broken");
        issue.OriginatorId.ShouldBe(originator);
        issue.IsOpen.ShouldBeTrue();

        Service<EmailGateway>().Sent.ShouldContain(x => x.To == "triage@example.com" && x.Subject == "New issue: Login is broken");
    }

    [Fact]
    public async Task assigning_an_issue_emails_the_assignee()
    {
        var (_, created) = await Host.InvokeMessageAndWaitAsync<IssueCreated>(
            new CreateIssue(Guid.NewGuid(), "Upgrade to .NET 11", "Before it ships"));

        var leia = Service<UserRepository>().All().Single(x => x.Name == "Leia Organa");

        var tracked = await Host.ExecuteAndWaitAsync(() => Host.Scenario(x =>
        {
            x.Post.Json(new AssignIssue(created!.Id, leia.Id)).ToUrl("/issues/assign");
        }));

        tracked.Executed.SingleMessage<IssueAssigned>().Id.ShouldBe(created!.Id);
        Service<IssueRepository>().Get(created.Id).AssigneeId.ShouldBe(leia.Id);
        Service<EmailGateway>().Sent.ShouldContain(x => x.To == "leia@example.com" && x.Subject == "You've been assigned: Upgrade to .NET 11");
    }

    [Fact]
    public async Task an_unknown_issue_is_a_404()
    {
        await Host.Scenario(x =>
        {
            x.Get.Url($"/issues/{Guid.NewGuid()}");
            x.StatusCodeShouldBe(404);
        });
    }

    [Fact]
    public async Task lists_the_users_to_assign_issues_to()
    {
        var users = await Host.GetAsJson<User[]>("/users");
        users!.Select(x => x.Name).ShouldBe(["Han Solo", "Leia Organa"]);
    }
}
