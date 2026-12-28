using Microsoft.Extensions.Caching.Memory;

namespace kjeldsen.backend.code.engage.Dossiers;

/// <summary>
/// The segments each visitor was in at their last pageview. Engage works them out for every
/// pageview, but files them with the pageview about a minute later and has no live answer to
/// "which segments is this visitor in", only to "which variant of this page do they get".
/// </summary>
public interface ILatestSegments
{
    void Set(Guid visitorExternalId, IReadOnlyCollection<long> segmentIds);

    IReadOnlyCollection<long> Get(Guid visitorExternalId);
}

public class LatestSegments(IMemoryCache cache) : ILatestSegments
{
    // As long as Engage's own session.
    private static readonly TimeSpan Kept = TimeSpan.FromMinutes(30);

    public void Set(Guid visitorExternalId, IReadOnlyCollection<long> segmentIds)
        => cache.Set(Key(visitorExternalId), segmentIds, Kept);

    public IReadOnlyCollection<long> Get(Guid visitorExternalId)
        => cache.TryGetValue(Key(visitorExternalId), out IReadOnlyCollection<long>? ids) && ids is not null ? ids : [];

    private static string Key(Guid visitorExternalId) => $"engage-latest-segments:{visitorExternalId}";
}
