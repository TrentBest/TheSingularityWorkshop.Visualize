using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerBucketCacheTests
{
    [Fact]
    public void Cache_RetainsPreviousOutputUntilMatchingCandidatePublishes()
    {
        var cache = new VisualizerBucketCache<string>();
        var initial = Request(10, 20, 1, VisualizerBucketRefreshState.Invalidated);
        var firstTicket = cache.BeginRefresh(initial);
        Assert.True(cache.TryPublish(firstTicket, initial, "far-city-v1"));

        var changed = Request(10, 20, 2, VisualizerBucketRefreshState.Due);
        Assert.True(cache.TryGet(changed, out var fallback));
        Assert.Equal("far-city-v1", fallback!.Payload);
        Assert.False(fallback.IsCurrent);

        var replacement = cache.BeginRefresh(changed);
        Assert.True(cache.TryGet(changed, out fallback));
        Assert.Equal("far-city-v1", fallback!.Payload);

        var currentRequest = Request(10, 20, 2, VisualizerBucketRefreshState.Valid);
        Assert.True(cache.TryPublish(replacement, currentRequest, "far-city-v2"));
        Assert.True(cache.TryGet(currentRequest, out var current));
        Assert.Equal("far-city-v2", current!.Payload);
        Assert.True(current.IsCurrent);
    }

    [Fact]
    public void Cache_RejectsSupersededAndRevisionStaleCandidates()
    {
        var cache = new VisualizerBucketCache<string>();
        var first = Request(1, 2, 1, VisualizerBucketRefreshState.Due);
        var staleTicket = cache.BeginRefresh(first);
        var latest = Request(1, 2, 2, VisualizerBucketRefreshState.Invalidated);
        var latestTicket = cache.BeginRefresh(latest);

        Assert.False(cache.TryPublish(staleTicket, first, "stale"));
        Assert.False(cache.TryPublish(latestTicket, first, "wrong-revision"));
        Assert.True(cache.TryPublish(latestTicket, latest, "accepted"));
    }

    [Fact]
    public void Cache_IsolatesBucketsWithinAndAcrossHorizons()
    {
        var cache = new VisualizerBucketCache<string>();
        var near = Request(1, 10, 1, VisualizerBucketRefreshState.Due);
        var far = Request(1, 11, 1, VisualizerBucketRefreshState.Due);
        var otherObserver = Request(2, 10, 1, VisualizerBucketRefreshState.Due);

        foreach (var request in new[] { near, far, otherObserver })
        {
            var ticket = cache.BeginRefresh(request);
            Assert.True(cache.TryPublish(ticket, request, $"{request.EventHorizonId}:{request.BucketId}"));
        }

        Assert.True(cache.TryGet(Request(1, 10, 1, VisualizerBucketRefreshState.Valid), out var nearOutput));
        Assert.True(cache.TryGet(Request(1, 11, 1, VisualizerBucketRefreshState.Valid), out var farOutput));
        Assert.True(cache.TryGet(Request(2, 10, 1, VisualizerBucketRefreshState.Valid), out var observerOutput));
        Assert.Equal("1:10", nearOutput!.Payload);
        Assert.Equal("1:11", farOutput!.Payload);
        Assert.Equal("2:10", observerOutput!.Payload);
    }


    [Fact]
    public void Cache_RejectsCandidatesWhenAnyIndependentRevisionOrBucketNameChanges()
    {
        var cache = new VisualizerBucketCache<string>();
        var staleRequests = new[]
        {
            Request(7, 1, 1, VisualizerBucketRefreshState.Due, sourceRevision: 2),
            Request(7, 2, 1, VisualizerBucketRefreshState.Due, membershipRevision: 2),
            Request(7, 3, 1, VisualizerBucketRefreshState.Due, resourceRevision: 2),
            Request(7, 4, 1, VisualizerBucketRefreshState.Due, observerRevision: 2),
            Request(7, 5, 1, VisualizerBucketRefreshState.Due, dependencyRevision: 2),
            Request(7, 6, 1, VisualizerBucketRefreshState.Due, bucketName: "renamed-bucket")
        };

        foreach (var staleRequest in staleRequests)
        {
            var original = Request(7, staleRequest.BucketId, 1, VisualizerBucketRefreshState.Due);
            var ticket = cache.BeginRefresh(original);
            Assert.False(cache.TryPublish(ticket, staleRequest, "stale-candidate"));
        }
    }


    [Fact]
    public void Cache_ReusesUnchangedOutputsAndRefreshesOnlyChangedBucketAmongOneThousand()
    {
        const int bucketCount = 1000;
        var cache = new VisualizerBucketCache<string>();

        for (var bucket = 1; bucket <= bucketCount; bucket++)
        {
            var request = Request(42, (ulong)bucket, 1, VisualizerBucketRefreshState.Due);
            var ticket = cache.BeginRefresh(request);
            Assert.True(cache.TryPublish(ticket, request, $"payload-{bucket}-v1"));
        }

        var currentCount = 0;
        var staleCount = 0;
        VisualizerBucketWorkRequest? changedRequest = null;
        for (var bucket = 1; bucket <= bucketCount; bucket++)
        {
            var revision = bucket == 500 ? 2UL : 1UL;
            var request = Request(42, (ulong)bucket, revision, VisualizerBucketRefreshState.Valid);
            Assert.True(cache.TryGet(request, out var snapshot));
            if (snapshot!.IsCurrent)
                currentCount++;
            else
            {
                staleCount++;
                changedRequest = Request(42, (ulong)bucket, revision, VisualizerBucketRefreshState.Due);
            }
        }

        Assert.Equal(bucketCount - 1, currentCount);
        Assert.Equal(1, staleCount);
        Assert.NotNull(changedRequest);

        var refresh = cache.BeginRefresh(changedRequest!);
        Assert.True(cache.TryPublish(refresh, changedRequest!, "payload-500-v2"));

        Assert.True(cache.TryGet(Request(42, 500, 2, VisualizerBucketRefreshState.Valid), out var refreshed));
        Assert.True(refreshed!.IsCurrent);
        Assert.Equal("payload-500-v2", refreshed.Payload);
    }

    private static VisualizerBucketWorkRequest Request(
        ulong horizon, ulong bucket, ulong sourceRevision, VisualizerBucketRefreshState state,
        ulong membershipRevision = 1, ulong resourceRevision = 1, ulong observerRevision = 1,
        ulong dependencyRevision = 1, string? bucketName = null) =>
        new(horizon, bucket, bucketName ?? $"bucket-{bucket}", sourceRevision,
            membershipRevision, resourceRevision, observerRevision, dependencyRevision, state);
}
