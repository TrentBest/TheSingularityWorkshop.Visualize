using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerBucketFrameSnapshotTests
{
    [Fact]
    public void FrameSnapshot_ClassifiesCurrentFallbackAndMissingOutputsInRequestOrder()
    {
        var cache = new VisualizerBucketCache<string>();
        var currentRequest = Request(1, 10, 1, VisualizerBucketRefreshState.Due);
        Publish(cache, currentRequest, "near-v1");

        var fallbackRequest = Request(1, 11, 2, VisualizerBucketRefreshState.Due);
        var fallbackTicket = cache.BeginRefresh(Request(1, 11, 1, VisualizerBucketRefreshState.Due));
        Assert.True(cache.TryPublish(
            fallbackTicket,
            Request(1, 11, 1, VisualizerBucketRefreshState.Valid),
            "middle-v1"));

        var requests = new[]
        {
            Request(1, 10, 1, VisualizerBucketRefreshState.Valid),
            fallbackRequest,
            Request(1, 12, 1, VisualizerBucketRefreshState.Invalidated)
        };
        var outputs = cache.GetSnapshot(requests);

        var snapshot = VisualizerBucketFrameSnapshot<string>.Capture(requests, outputs);

        Assert.Equal(
            new[]
            {
                VisualizerBucketFrameEntryState.Current,
                VisualizerBucketFrameEntryState.StaleFallback,
                VisualizerBucketFrameEntryState.Missing
            },
            snapshot.Entries.Select(entry => entry.State));
        Assert.Equal(new[] { "near-v1", "middle-v1", null }, snapshot.Entries
            .Select(entry => entry.Output?.Payload).ToArray());
        Assert.Equal(1, snapshot.CurrentCount);
        Assert.Equal(1, snapshot.FallbackCount);
        Assert.Equal(1, snapshot.MissingCount);
        Assert.Equal(2, snapshot.RequestedRefreshCount);
        Assert.False(snapshot.HasAllOutputs);
        Assert.False(snapshot.IsFullyCurrent);
    }

    [Fact]
    public void FrameSnapshot_ReportsCompleteFallbackSetWithoutCallingItFullyCurrent()
    {
        var cache = new VisualizerBucketCache<string>();
        var oldRequest = Request(4, 20, 1, VisualizerBucketRefreshState.Due);
        Publish(cache, oldRequest, "last-valid");
        var changedRequest = Request(4, 20, 2, VisualizerBucketRefreshState.Due);

        var snapshot = VisualizerBucketFrameSnapshot<string>.Capture(
            new[] { changedRequest },
            cache.GetSnapshot(new[] { changedRequest }));

        Assert.True(snapshot.HasAllOutputs);
        Assert.False(snapshot.IsFullyCurrent);
        Assert.Equal(0, snapshot.CurrentCount);
        Assert.Equal(1, snapshot.FallbackCount);
        Assert.Equal(0, snapshot.MissingCount);
        Assert.Equal("last-valid", snapshot.Entries[0].Output!.Payload);
    }

    [Fact]
    public void FrameSnapshot_PreservesDuplicateRequestsAndTheirOutputPositions()
    {
        var cache = new VisualizerBucketCache<string>();
        var request = Request(2, 30, 5, VisualizerBucketRefreshState.Due);
        Publish(cache, request, "same-output");
        var current = WithState(request, VisualizerBucketRefreshState.Valid);
        var requests = new[] { current, current };

        var snapshot = VisualizerBucketFrameSnapshot<string>.Capture(
            requests, cache.GetSnapshot(requests));

        Assert.Equal(2, snapshot.Entries.Count);
        Assert.Same(snapshot.Entries[0].Output!.Payload, snapshot.Entries[1].Output!.Payload);
        Assert.Equal(2, snapshot.CurrentCount);
        Assert.True(snapshot.IsFullyCurrent);
    }

    [Fact]
    public void FrameSnapshot_RejectsDifferentObserverRevisions()
    {
        var requests = new[]
        {
            Request(1, 1, 1, VisualizerBucketRefreshState.Valid, observerRevision: 8),
            Request(1, 2, 1, VisualizerBucketRefreshState.Valid, observerRevision: 9)
        };

        var error = Assert.Throws<ArgumentException>(() =>
            VisualizerBucketFrameSnapshot<string>.Capture(requests, new VisualizerBucketCacheSnapshot<string>?[2]));

        Assert.Contains("one observer revision", error.Message);
    }

    [Fact]
    public void FrameSnapshot_RejectsOutputFromDifferentBucketIdentity()
    {
        var request = Request(1, 10, 1, VisualizerBucketRefreshState.Valid);
        var wrongBucket = Request(1, 11, 1, VisualizerBucketRefreshState.Valid);
        var output = new VisualizerBucketCacheSnapshot<string>("wrong", wrongBucket, true);

        var error = Assert.Throws<ArgumentException>(() =>
            VisualizerBucketFrameSnapshot<string>.Capture(new[] { request }, new[] { output }));

        Assert.Contains("different Event Horizon or bucket identity", error.Message);
    }

    [Fact]
    public void FrameSnapshot_RejectsOutputClaimedCurrentForStaleRequest()
    {
        var request = Request(1, 10, 2, VisualizerBucketRefreshState.Due);
        var oldRequest = Request(1, 10, 1, VisualizerBucketRefreshState.Valid);
        var output = new VisualizerBucketCacheSnapshot<string>("old", oldRequest, true);

        var error = Assert.Throws<ArgumentException>(() =>
            VisualizerBucketFrameSnapshot<string>.Capture(new[] { request }, new[] { output }));

        Assert.Contains("marked current", error.Message);
    }

    [Fact]
    public void FrameSnapshot_RequiresOneOutputSlotPerRequest()
    {
        var requests = new[] { Request(1, 10, 1, VisualizerBucketRefreshState.Valid) };

        var error = Assert.Throws<ArgumentException>(() =>
            VisualizerBucketFrameSnapshot<string>.Capture(
                requests, Array.Empty<VisualizerBucketCacheSnapshot<string>?>()));

        Assert.Contains("exactly one entry", error.Message);
    }

    private static void Publish(VisualizerBucketCache<string> cache, VisualizerBucketWorkRequest request, string payload)
    {
        var ticket = cache.BeginRefresh(request);
        Assert.True(cache.TryPublish(ticket, WithState(request, VisualizerBucketRefreshState.Valid), payload));
    }

    private static VisualizerBucketWorkRequest WithState(
        VisualizerBucketWorkRequest request, VisualizerBucketRefreshState state) =>
        new(request.EventHorizonId, request.BucketId, request.BucketName,
            request.SourceRevision, request.MembershipRevision, request.ResourceRevision,
            request.ObserverRevision, request.DependencyRevision, state);

    private static VisualizerBucketWorkRequest Request(
        ulong horizon, ulong bucket, ulong sourceRevision, VisualizerBucketRefreshState state,
        ulong membershipRevision = 1, ulong resourceRevision = 1, ulong observerRevision = 1,
        ulong dependencyRevision = 1) =>
        new(horizon, bucket, $"bucket-{bucket}", sourceRevision,
            membershipRevision, resourceRevision, observerRevision, dependencyRevision, state);
}
