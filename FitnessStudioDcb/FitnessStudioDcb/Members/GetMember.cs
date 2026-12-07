using JasperFx.Events.Tags;
using Marten;
using Wolverine.Http;
using Wolverine.Persistence;

namespace FitnessStudioDcb.Members;

public record TimelineEntry(long Sequence, string EventType, object Data);

public static class GetMemberEndpoints
{
    // The MemberActivity document the IdentityFromTag projection keeps, loaded by id. Unknown member: 404
    [WolverineGet("/api/members/{id}")]
    public static MemberActivity Get([Entity] MemberActivity activity) => activity;

    #region sample_fitness_studio_query_by_tags

    // Every event tagged with the member, in the order they were appended, across every stream they are on: the
    // member's own, each booking's, and each cancelled class's
    [WolverineGet("/api/members/{memberId}/timeline")]
    public static async Task<IReadOnlyList<TimelineEntry>> GetTimeline(Guid memberId, IQuerySession session,
        CancellationToken cancellation)
    {
        var events = await session.Events.QueryByTagsAsync(EventTagQuery.For(new MemberId(memberId)), cancellation);
        return events.Select(e => new TimelineEntry(e.Sequence, e.EventTypeName, e.Data)).ToList();
    }

    #endregion
}
