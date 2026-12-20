using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class LightingShadowBucketHandoffTests
{
    [Fact]
    public void LightingAndShadowsPublishIndependentlyButFrameReadinessRequiresBothCurrent()
    {
        var lightingCache = new VisualizerBucketCache<string>();
        var shadowCache = new VisualizerBucketCache<string>();
        var lightingDue = Request(101, "Lighting", 4, VisualizerBucketRefreshState.Due);
        var shadowsDue = Request(102, "Shadows", 9, VisualizerBucketRefreshState.Due);

        var lightingTicket = lightingCache.BeginRefresh(lightingDue);
        var shadowTicket = shadowCache.BeginRefresh(shadowsDue);
        Assert.True(lightingCache.TryPublish(lightingTicket, WithState(lightingDue, VisualizerBucketRefreshState.Valid), "lighting-resource-v4"));

        var lightingSnapshot = Capture(lightingCache, WithState(lightingDue, VisualizerBucketRefreshState.Valid));
        var shadowSnapshot = Capture(shadowCache, shadowsDue);
        Assert.True(lightingSnapshot.IsFullyCurrent);
        Assert.False(shadowSnapshot.HasAllOutputs);
        Assert.False(shadowSnapshot.IsFullyCurrent);
        Assert.False(IsFrameReady(lightingSnapshot, shadowSnapshot));

        Assert.True(shadowCache.TryPublish(shadowTicket, WithState(shadowsDue, VisualizerBucketRefreshState.Valid), "shadow-resource-v9"));
        shadowSnapshot = Capture(shadowCache, WithState(shadowsDue, VisualizerBucketRefreshState.Valid));
        Assert.True(IsFrameReady(lightingSnapshot, shadowSnapshot));

        var changedLighting = Request(101, "Lighting", 5, VisualizerBucketRefreshState.Invalidated);
        var changedShadows = Request(102, "Shadows", 10, VisualizerBucketRefreshState.Invalidated);
        var lightingFallback = Capture(lightingCache, changedLighting);
        var shadowFallback = Capture(shadowCache, changedShadows);
        Assert.Equal(VisualizerBucketFrameEntryState.StaleFallback, lightingFallback.Entries[0].State);
        Assert.Equal(VisualizerBucketFrameEntryState.StaleFallback, shadowFallback.Entries[0].State);
        Assert.False(IsFrameReady(lightingFallback, shadowFallback));

        var lightingRefresh = lightingCache.BeginRefresh(changedLighting);
        Assert.True(lightingCache.TryPublish(lightingRefresh, WithState(changedLighting, VisualizerBucketRefreshState.Valid), "lighting-resource-v5"));
        var refreshedLighting = Capture(lightingCache, WithState(changedLighting, VisualizerBucketRefreshState.Valid));
        Assert.True(refreshedLighting.IsFullyCurrent);
        Assert.False(IsFrameReady(refreshedLighting, shadowFallback));

        var shadowRefresh = shadowCache.BeginRefresh(changedShadows);
        Assert.True(shadowCache.TryPublish(shadowRefresh, WithState(changedShadows, VisualizerBucketRefreshState.Valid), "shadow-resource-v10"));
        var refreshedShadows = Capture(shadowCache, WithState(changedShadows, VisualizerBucketRefreshState.Valid));
        Assert.True(IsFrameReady(refreshedLighting, refreshedShadows));
    }

    private static bool IsFrameReady(
        VisualizerBucketFrameSnapshot<string> lighting,
        VisualizerBucketFrameSnapshot<string> shadows) =>
        lighting.IsFullyCurrent && shadows.IsFullyCurrent;

    private static VisualizerBucketFrameSnapshot<string> Capture(
        VisualizerBucketCache<string> cache, VisualizerBucketWorkRequest request)
    {
        var requests = new[] { request };
        return VisualizerBucketFrameSnapshot<string>.Capture(requests, cache.GetSnapshot(requests));
    }

    private static VisualizerBucketWorkRequest WithState(
        VisualizerBucketWorkRequest request, VisualizerBucketRefreshState state) =>
        new(request.EventHorizonId, request.BucketId, request.BucketName,
            request.SourceRevision, request.MembershipRevision, request.ResourceRevision,
            request.ObserverRevision, request.DependencyRevision, state);

    private static VisualizerBucketWorkRequest Request(
        ulong bucket, string name, ulong sourceRevision, VisualizerBucketRefreshState state) =>
        new(7, bucket, name, sourceRevision, membershipRevision: 2, resourceRevision: 3,
            observerRevision: 11, dependencyRevision: sourceRevision, refreshState: state);
}
