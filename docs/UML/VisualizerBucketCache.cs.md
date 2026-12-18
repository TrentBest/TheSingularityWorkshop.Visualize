# UML — `VisualizerBucketCache.cs`

**Source:** [`VisualizerBucketCache.cs`](../../VisualizerBucketCache.cs)

## Responsibility

Consumes Renderer-owned Event Horizon and named-bucket identities plus their refresh state and revision vector. It provides a thread-safe CPU-side publication gate so a previously published bucket payload remains available while a replacement is prepared, and only a completed candidate for the latest matching identity and revisions can replace it.

Visualize consumes upstream classification. This type does not calculate Event Horizons, assign buckets, or decide refresh policy.

## Class diagram

```mermaid
classDiagram
    class VisualizerBucketRefreshState {
      <<enumeration>>
      Valid
      Due
      Invalidated
    }
    class VisualizerBucketWorkRequest {
      +ulong EventHorizonId
      +ulong BucketId
      +string BucketName
      +ulong SourceRevision
      +ulong MembershipRevision
      +ulong ResourceRevision
      +ulong ObserverRevision
      +ulong DependencyRevision
      +VisualizerBucketRefreshState RefreshState
    }
    class VisualizerBucketRefreshTicket {
      +ulong EventHorizonId
      +ulong BucketId
      +long Generation
      +VisualizerBucketWorkRequest Work
    }
    class VisualizerBucketCacheSnapshot~TPayload~ {
      +TPayload Payload
      +VisualizerBucketWorkRequest ProducedFor
      +bool IsCurrent
    }
    class VisualizerBucketCache~TPayload~ {
      +TryGet(request, snapshot) bool
      +GetSnapshot(requests) IReadOnlyList~Snapshot~
      +BeginRefresh(request) VisualizerBucketRefreshTicket
      +TryPublish(ticket, currentRequest, candidate) bool
      +RemoveBucket(eventHorizonId, bucketId) bool
      +Clear() void
    }
    VisualizerBucketCache ..> VisualizerBucketWorkRequest : consumes
    VisualizerBucketCache ..> VisualizerBucketRefreshTicket : issues
    VisualizerBucketCache ..> VisualizerBucketCacheSnapshot : returns
    VisualizerBucketWorkRequest --> VisualizerBucketRefreshState
```

## Contract and lifecycle

1. A consumer supplies the upstream horizon/bucket identity, name, revision vector, and refresh state.
2. `TryGet` returns the last published payload when one exists. `IsCurrent` is true only when upstream state is `Valid` and the identity/revision vector still matches. A stale payload can remain a fallback; it is not relabeled current.
3. `GetSnapshot` captures all requested bucket entries under one cache lock and returns them in request order. Missing entries are null; stale entries remain available with `IsCurrent == false`; repeated identities preserve repeated positions and the same captured payload reference.
4. `BeginRefresh` accepts only `Due` or `Invalidated` requests and issues a cache-wide monotonically increasing generation ticket. Only in-flight generations are retained, so removed/recreated bucket identities cannot accidentally reuse an old ticket generation.
5. `TryPublish` atomically replaces the previous payload only when the ticket is the latest generation, the current request matches the ticket's complete identity/revision vector, **and the current upstream state is `Valid`**. Matching revisions while the request remains `Due` or `Invalidated` are insufficient; those candidates are rejected.
6. Horizon and bucket IDs form the cache key, so equal bucket IDs in different horizons remain isolated.
7. `RemoveBucket` drops the published reference for one identity and invalidates its pending ticket. `Clear` drops all published references and invalidates all pending tickets. Neither method disposes payloads; the resource owner controls teardown.

The refresh-state value is intentionally excluded from revision-vector equality so a request can transition from `Due` during preparation to `Valid` after upstream completion without changing work identity. Publication separately requires that completed `Valid` state.

## Ownership and dependencies

- **Renderer:** owns Event Horizon/bucket classification and due/valid/invalidated policy.
- **Visualize:** owns the payload representation and the work that produces it; this cache only gates publication.
- **Composition host:** remains responsible for coordinating dependencies and execution order.
- **GPU/backend:** not referenced. Payloads are opaque `TPayload` values.

## Evidence

Focused tests in `tests/TheSingularityWorkshop.Visualize.Tests/VisualizerBucketCacheTests.cs` cover retaining the previous output during refresh, rejecting candidates before upstream completion, rejecting superseded and revision-stale candidates across every revision dimension, validating the due-to-valid publication transition, isolating buckets across horizons, capturing ordered multi-bucket snapshots with explicit missing/stale entries, removing one bucket, clearing the cache, and rejecting in-flight tickets invalidated by either operation. A deterministic 1,000-bucket fixture verifies that a single source revision change leaves 999 cached outputs current and refreshes only the affected bucket.

This is a CPU-side publication primitive. The 1,000-bucket test is a correctness/scale fixture, not a throughput benchmark. It does **not** demonstrate GPU residency, a persistent GPU cache, image composition, depth/coverage reprojection, scheduling, throughput, or physical-GPU performance. The current Renderer-to-Visualize adapter still needs to carry the authoritative horizon and named-bucket contract before this cache can be wired to live upstream work.
