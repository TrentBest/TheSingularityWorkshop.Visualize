# Bucket cache publication contract

`VisualizerBucketCache<TPayload>` is the first executable Visualize-owned cache/publication seam for the incremental image-assembly pipeline.

## Ownership and input

The cache consumes a `VisualizerBucketWorkRequest` that carries opaque Event Horizon identity, upstream bucket identity/name, independent source/membership/resource/observer/dependency revisions, and the upstream refresh state. Those values are supplied by the Renderer/host handoff; Visualize does not derive horizons, invent buckets, or decide upstream scheduling policy.

Visualize owns the resulting payload and its replacement lifecycle. `TPayload` is deliberately opaque so this CPU publication gate does not pretend that a test payload is a GPU allocation or a compositor.

## Replacement lifecycle

1. A `Valid` request can reuse its matching cached output.
2. A `Due` or `Invalidated` request can begin a replacement and receives a generation ticket.
3. The prior output remains retrievable while the replacement is prepared; its snapshot reports `IsCurrent = false`.
4. A candidate is atomically published only when its ticket is still the newest, the complete identity/revision vector still matches, **and the upstream owner reports the request as `Valid`**. Matching revisions alone do not prove that preparation completed. `Due` and `Invalidated` requests are rejected as publication targets.
5. A superseded, stale, incomplete, or still-invalid candidate is rejected without replacing the prior output.
6. `RemoveBucket` drops one removed bucket's published reference and invalidates its in-flight ticket; `Clear` drops all outputs and invalidates every in-flight ticket. Neither method disposes payloads—the caller that owns GPU/resource payloads remains responsible for their teardown.

The cache isolates identical bucket IDs belonging to different Event Horizons. It is thread-safe for individual operations. Callers still own frame-level coordination when reading multiple buckets as one coherent composition.

## Evidence boundary

Refresh tickets use a cache-wide monotonically increasing generation and are retained only while in flight. This prevents an old ticket from becoming valid again after a bucket is removed and later recreated, without retaining a generation tombstone for every historical bucket identity. Tests cover independent horizon/bucket identity, each source/membership/resource/observer/dependency revision dimension, bucket-name mismatch, superseded candidate rejection, rejection before upstream completion, due-to-valid publication, fallback retention, atomic replacement, bucket removal, full cache clear, and invalidation of pending tickets. A deterministic 1,000-bucket test confirms that one source-revision change leaves 999 outputs current and refreshes only the affected bucket; it also captures the payload references immediately before that refresh and proves the neighboring buckets still expose those exact published objects afterward. This is a CPU correctness/scale fixture, not a throughput benchmark. It does not prove GPU residency, image composition, depth/coverage reprojection, device synchronization, or physical-GPU performance. A concrete Renderer handoff adapter is still required before this contract can consume live authoritative bucket assignments.


## Upstream Renderer lifecycle progress — 2026-12-14

Renderer's latest consumer response states that its bucket primitive exposes completion/reuse gates through `TryCompleteRefresh` and `TryRecordReuse`. Those methods are upstream lifecycle evidence, not a substitute for the still-proposed immutable observer/horizon/bucket frame batch. This cache does not call those methods, infer their outcomes, or establish authoritative batch completeness. The adapter remains blocked on Renderer-owned acceptance tests and implemented batch types.
