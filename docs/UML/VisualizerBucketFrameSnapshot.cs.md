# UML — `VisualizerBucketFrameSnapshot.cs`

**Source:** [`VisualizerBucketFrameSnapshot.cs`](../../VisualizerBucketFrameSnapshot.cs)

## Responsibility

Turns one authoritative request vector and one atomic `VisualizerBucketCache.GetSnapshot` result into a single immutable, request-ordered view of available bucket outputs for a display-frame assembly opportunity. It classifies each contribution as current, stale fallback, or missing without deciding upstream policy or claiming that stale image coverage is safe.

## Class diagram

```mermaid
classDiagram
    class VisualizerBucketFrameEntryState {
      <<enumeration>>
      Current
      StaleFallback
      Missing
    }
    class VisualizerBucketFrameEntry~TPayload~ {
      +VisualizerBucketWorkRequest Request
      +VisualizerBucketCacheSnapshot Output
      +VisualizerBucketFrameEntryState State
    }
    class VisualizerBucketFrameSnapshot~TPayload~ {
      +IReadOnlyList Entries
      +int CurrentCount
      +int FallbackCount
      +int MissingCount
      +int RequestedRefreshCount
      +bool HasAllOutputs
      +bool IsFullyCurrent
      +Capture(requests, outputs) Snapshot
    }
    VisualizerBucketFrameSnapshot ..> VisualizerBucketFrameEntry : contains in request order
    VisualizerBucketFrameSnapshot ..> VisualizerBucketCacheSnapshot : classifies
    VisualizerBucketFrameSnapshot ..> VisualizerBucketWorkRequest : validates
```

## Capture contract

1. The request and output vectors must have equal length; each output slot corresponds to the request at the same index.
2. All requests must use one observer revision.
3. A non-null output must belong to the exact Event-Horizon/bucket identity and stable bucket name requested at that position.
4. An output is `Current` only when the upstream request is `Valid`, all source/membership/resource/observer/dependency revisions match, and the cache snapshot itself reports current.
5. An existing output that is not current is retained as `StaleFallback`; an absent output is `Missing`.
6. Duplicate requests remain duplicate entries and preserve their request positions.

## Summary semantics

- `HasAllOutputs` means every request has some published output, including stale fallbacks.
- `IsFullyCurrent` means every request has a current output and no fallback is required.
- `CurrentCount`, `FallbackCount`, `MissingCount`, and `RequestedRefreshCount` are deterministic CPU-side availability metrics.

A stale fallback is continuity data, not a guarantee that its coverage remains valid after observer movement. A future compositor must validate depth/coverage and disocclusion before reusing or reprojecting it.

## Ownership and evidence boundary

- **Renderer:** owns authoritative horizon/bucket identity and refresh disposition.
- **Visualize:** validates the consumer-side request/output correspondence and owns visual materialization/composition.
- **Composition host:** owns dependency scheduling and publication gates across systems.
- **Host:** owns the presentation surface lifecycle.

Focused tests cover current/fallback/missing classification, complete-but-stale availability, duplicate ordering, mixed-observer rejection, wrong-bucket rejection, inconsistent current claims, and cardinality mismatch. This is an immutable CPU metadata snapshot. It does not ingest Renderer batches, schedule work, compose pixels, validate reprojection coverage, allocate GPU resources, or prove physical-GPU execution.
