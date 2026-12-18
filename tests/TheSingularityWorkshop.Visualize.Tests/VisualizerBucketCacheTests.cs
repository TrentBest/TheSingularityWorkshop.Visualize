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
        Assert.True(cache.TryPublish(firstTicket, Request(10, 20, 1, VisualizerBucketRefreshState.Valid), "far-city-v1"));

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
    public void Cache_RejectsCandidateUntilUpstreamReportsCompletedValidOutput()
    {
        var cache = new VisualizerBucketCache<string>();
        var due = Request(3, 4, 8, VisualizerBucketRefreshState.Due);
        var ticket = cache.BeginRefresh(due);

        Assert.False(cache.TryPublish(ticket, due, "not-yet-complete"));
        Assert.False(cache.TryGet(due, out _));

        var invalidated = Request(3, 4, 8, VisualizerBucketRefreshState.Invalidated);
        Assert.False(cache.TryPublish(ticket, invalidated, "still-invalid"));

        var completed = Request(3, 4, 8, VisualizerBucketRefreshState.Valid);
        Assert.True(cache.TryPublish(ticket, completed, "completed"));
        Assert.True(cache.TryGet(completed, out var current));
        Assert.Equal("completed", current!.Payload);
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

        Assert.False(cache.TryPublish(staleTicket, Request(1, 2, 1, VisualizerBucketRefreshState.Valid), "stale"));
        Assert.False(cache.TryPublish(latestTicket, Request(1, 2, 1, VisualizerBucketRefreshState.Valid), "wrong-revision"));
        Assert.True(cache.TryPublish(latestTicket, Request(1, 2, 2, VisualizerBucketRefreshState.Valid), "accepted"));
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
            var completed = WithState(request, VisualizerBucketRefreshState.Valid);
            Assert.True(cache.TryPublish(ticket, completed, $"{request.EventHorizonId}:{request.BucketId}"));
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
            Request(7, 1, 2, VisualizerBucketRefreshState.Due),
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
            Assert.False(cache.TryPublish(ticket, WithState(staleRequest, VisualizerBucketRefreshState.Valid), "stale-candidate"));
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
            Assert.True(cache.TryPublish(ticket, WithState(request, VisualizerBucketRefreshState.Valid), $"payload-{bucket}-v1"));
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

        Assert.True(cache.TryGet(Request(42, 499, 1, VisualizerBucketRefreshState.Valid), out var farBefore));
        Assert.True(cache.TryGet(Request(42, 501, 1, VisualizerBucketRefreshState.Valid), out var otherFarBefore));

        var refresh = cache.BeginRefresh(changedRequest!);
        var completedRequest = WithState(changedRequest!, VisualizerBucketRefreshState.Valid);
        Assert.True(cache.TryPublish(refresh, completedRequest, "payload-500-v2"));

        Assert.True(cache.TryGet(Request(42, 500, 2, VisualizerBucketRefreshState.Valid), out var refreshed));
        Assert.True(refreshed!.IsCurrent);
        Assert.Equal("payload-500-v2", refreshed.Payload);

        // A targeted refresh must not replace unaffected neighboring bucket payloads.
        Assert.True(cache.TryGet(Request(42, 499, 1, VisualizerBucketRefreshState.Valid), out var farAfter));
        Assert.True(cache.TryGet(Request(42, 501, 1, VisualizerBucketRefreshState.Valid), out var otherFarAfter));
        Assert.Same(farBefore!.Payload, farAfter!.Payload);
        Assert.Same(otherFarBefore!.Payload, otherFarAfter!.Payload);
        Assert.True(farAfter.IsCurrent);
        Assert.True(otherFarAfter.IsCurrent);
    }

    [Fact]
    public void Cache_CapturesOrderedMultiBucketSnapshotWithMissingAndStaleEntries()
    {
        var cache = new VisualizerBucketCache<string>();
        var near = Request(8, 1, 1, VisualizerBucketRefreshState.Due);
        var far = Request(8, 2, 4, VisualizerBucketRefreshState.Due);

        var nearTicket = cache.BeginRefresh(near);
        var farTicket = cache.BeginRefresh(far);
        Assert.True(cache.TryPublish(nearTicket, WithState(near, VisualizerBucketRefreshState.Valid), "near-v1"));
        Assert.True(cache.TryPublish(farTicket, WithState(far, VisualizerBucketRefreshState.Valid), "far-v4"));

        var requests = new[]
        {
            Request(8, 2, 4, VisualizerBucketRefreshState.Valid),
            Request(8, 99, 1, VisualizerBucketRefreshState.Valid),
            Request(8, 1, 2, VisualizerBucketRefreshState.Due),
            Request(8, 2, 4, VisualizerBucketRefreshState.Valid)
        };

        var snapshot = cache.GetSnapshot(requests);

        Assert.Equal(4, snapshot.Count);
        Assert.Equal("far-v4", snapshot[0]!.Payload);
        Assert.True(snapshot[0]!.IsCurrent);
        Assert.Null(snapshot[1]);
        Assert.Equal("near-v1", snapshot[2]!.Payload);
        Assert.False(snapshot[2]!.IsCurrent);
        Assert.Equal("far-v4", snapshot[3]!.Payload);
        Assert.Same(snapshot[0]!.Payload, snapshot[3]!.Payload);
        Assert.Equal(new ulong[] { 2, 1, 2 },
            snapshot.Where(item => item is not null).Select(item => item!.ProducedFor.BucketId));
    }

    [Fact]
    public void Cache_RejectsMultiBucketSnapshotWithMixedObserverRevisions()
    {
        var cache = new VisualizerBucketCache<string>();
        var requests = new[]
        {
            Request(8, 1, 1, VisualizerBucketRefreshState.Valid, observerRevision: 10),
            Request(8, 2, 1, VisualizerBucketRefreshState.Valid, observerRevision: 11)
        };

        var error = Assert.Throws<ArgumentException>(() => cache.GetSnapshot(requests));

        Assert.Contains("one observer revision", error.Message);
        Assert.Equal("requests", error.ParamName);
    }

    [Fact]
    public void Cache_RemoveBucketDropsPublishedOutputAndInvalidatesInFlightTicketWithoutAba()
    {
        var cache = new VisualizerBucketCache<string>();
        var initial = Request(10, 20, 1, VisualizerBucketRefreshState.Invalidated);
        var initialTicket = cache.BeginRefresh(initial);
        Assert.True(cache.TryPublish(initialTicket, WithState(initial, VisualizerBucketRefreshState.Valid), "published-v1"));

        var pending = Request(10, 20, 2, VisualizerBucketRefreshState.Due);
        var pendingTicket = cache.BeginRefresh(pending);

        Assert.True(cache.RemoveBucket(10, 20));
        Assert.False(cache.TryGet(WithState(pending, VisualizerBucketRefreshState.Valid), out _));
        Assert.False(cache.TryPublish(
            pendingTicket,
            WithState(pending, VisualizerBucketRefreshState.Valid),
            "removed-bucket-stale-candidate"));

        var replacement = Request(10, 20, 3, VisualizerBucketRefreshState.Invalidated);
        var replacementTicket = cache.BeginRefresh(replacement);
        Assert.True(replacementTicket.Generation > pendingTicket.Generation);
        Assert.True(cache.TryPublish(
            replacementTicket,
            WithState(replacement, VisualizerBucketRefreshState.Valid),
            "recreated-v3"));
        Assert.True(cache.TryGet(WithState(replacement, VisualizerBucketRefreshState.Valid), out var current));
        Assert.Equal("recreated-v3", current!.Payload);
    }

    [Fact]
    public void Cache_RemoveMissingBucketStillInvalidatesItsPendingTicket()
    {
        var cache = new VisualizerBucketCache<string>();
        var pending = Request(10, 21, 1, VisualizerBucketRefreshState.Due);
        var ticket = cache.BeginRefresh(pending);

        Assert.False(cache.RemoveBucket(10, 21));
        Assert.False(cache.TryPublish(ticket, WithState(pending, VisualizerBucketRefreshState.Valid), "stale"));
    }

    [Fact]
    public void Cache_ClearDropsAllOutputsAndInvalidatesEveryInFlightTicket()
    {
        var cache = new VisualizerBucketCache<string>();
        var first = Request(12, 1, 1, VisualizerBucketRefreshState.Due);
        var second = Request(12, 2, 1, VisualizerBucketRefreshState.Due);
        var firstTicket = cache.BeginRefresh(first);
        var secondTicket = cache.BeginRefresh(second);
        Assert.True(cache.TryPublish(firstTicket, WithState(first, VisualizerBucketRefreshState.Valid), "first-v1"));
        Assert.True(cache.TryPublish(secondTicket, WithState(second, VisualizerBucketRefreshState.Valid), "second-v1"));

        var pendingFirst = Request(12, 1, 2, VisualizerBucketRefreshState.Due);
        var pendingSecond = Request(12, 2, 2, VisualizerBucketRefreshState.Invalidated);
        var pendingFirstTicket = cache.BeginRefresh(pendingFirst);
        var pendingSecondTicket = cache.BeginRefresh(pendingSecond);

        cache.Clear();

        Assert.False(cache.TryGet(WithState(pendingFirst, VisualizerBucketRefreshState.Valid), out _));
        Assert.False(cache.TryGet(WithState(pendingSecond, VisualizerBucketRefreshState.Valid), out _));
        Assert.False(cache.TryPublish(pendingFirstTicket, WithState(pendingFirst, VisualizerBucketRefreshState.Valid), "stale-first"));
        Assert.False(cache.TryPublish(pendingSecondTicket, WithState(pendingSecond, VisualizerBucketRefreshState.Valid), "stale-second"));

        var recreated = Request(12, 1, 3, VisualizerBucketRefreshState.Invalidated);
        var recreatedTicket = cache.BeginRefresh(recreated);
        Assert.True(recreatedTicket.Generation > pendingSecondTicket.Generation);
        Assert.True(cache.TryPublish(recreatedTicket, WithState(recreated, VisualizerBucketRefreshState.Valid), "first-v3"));
    }

    private static VisualizerBucketWorkRequest WithState(
        VisualizerBucketWorkRequest request, VisualizerBucketRefreshState state) =>
        new(request.EventHorizonId, request.BucketId, request.BucketName,
            request.SourceRevision, request.MembershipRevision, request.ResourceRevision,
            request.ObserverRevision, request.DependencyRevision, state);

    private static VisualizerBucketWorkRequest Request(
        ulong horizon, ulong bucket, ulong sourceRevision, VisualizerBucketRefreshState state,
        ulong membershipRevision = 1, ulong resourceRevision = 1, ulong observerRevision = 1,
        ulong dependencyRevision = 1, string? bucketName = null) =>
        new(horizon, bucket, bucketName ?? $"bucket-{bucket}", sourceRevision,
            membershipRevision, resourceRevision, observerRevision, dependencyRevision, state);
}
