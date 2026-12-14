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

        Assert.True(cache.TryPublish(replacement, changed, "far-city-v2"));
        var currentRequest = Request(10, 20, 2, VisualizerBucketRefreshState.Valid);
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

        Assert.True(cache.TryGet(near with { RefreshState = VisualizerBucketRefreshState.Valid }, out var nearOutput));
        Assert.True(cache.TryGet(far with { RefreshState = VisualizerBucketRefreshState.Valid }, out var farOutput));
        Assert.True(cache.TryGet(otherObserver with { RefreshState = VisualizerBucketRefreshState.Valid }, out var observerOutput));
        Assert.Equal("1:10", nearOutput!.Payload);
        Assert.Equal("1:11", farOutput!.Payload);
        Assert.Equal("2:10", observerOutput!.Payload);
    }

    private static VisualizerBucketWorkRequest Request(
        ulong horizon, ulong bucket, ulong sourceRevision, VisualizerBucketRefreshState state) =>
        new(horizon, bucket, $"bucket-{bucket}", sourceRevision, 1, 1, 1, 1, state);
}
