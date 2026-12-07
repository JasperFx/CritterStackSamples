using JasperFx.Events.Tags;
using Marten;
using Wolverine.Http;

namespace FitnessStudioDcb.Classes;

public static class GetClassRosterEndpoint
{
    #region sample_fitness_studio_aggregate_by_tags

    // A read-only fold of every event tagged with the class, whatever stream it is on. The tag queries are on a
    // query session; only FetchForWritingByTags needs a document session. No events: null, which is a 404
    [WolverineGet("/api/classes/{classId}/roster")]
    public static Task<ClassRoster?> Get(Guid classId, IQuerySession session, CancellationToken cancellation)
        => session.Events.AggregateByTagsAsync<ClassRoster>(EventTagQuery.For(new ClassId(classId)), cancellation);

    #endregion
}
