# Bucketed Image Assembly

## The architecture in one sentence

**Renderer classifies work into an Event Horizon and a named bucket; Visualize turns the contents of those buckets into visual resources and assembles the current image from both newly produced and still-valid cached results.**

Visualize is not a conventional scene renderer that walks every object, decides what it means, chooses its visual treatment, and rebuilds the entire scene every display frame. Its defining pipeline is an **incremental, bucketed image-assembly system**. The display image is current; its ingredients do not all need to be recomputed.

## Ownership is deliberately narrow

| Owner | Decision / responsibility |
| --- | --- |
| Experience and domain systems | What exists, what happened, identity, authoritative state, and interaction meaning |
| Physics / environmental simulation | Physical consequences and authoritative fields such as contact, displacement, density, and velocity |
| Renderer | Assigns observer-relative work to an Event Horizon and a named processing bucket; exposes classification and relevant invalidation/refresh state |
| FSM_API / composition host | Coordinates due processing groups, dependencies, execution order, and publication gates |
| Visualize | Interprets bucket contents as visual work; builds geometry/material/particle/volume/lighting resources; caches valid outputs; composes the image |
| Host / AnyApp | Owns surface/window lifecycle, presentation timing, device availability, and user-visible fallback |

Renderer must not prescribe Visualize's shaders, particle implementation, smoke representation, material model, draw strategy, or image layout. It tells Visualize **which Event Horizon and bucket own the work**. Visualize owns how that bucket is manifested. Visualize must not infer authoritative physical state from pixels or alter gameplay truth to make a cheaper image.

A bucket is a scheduling and invalidation partition, not necessarily a single visual primitive or texture. One bucket can expand into thousands of entities, instances, particle records, volume regions, materials, and GPU work items. Conversely, compatible buckets may share immutable GPU resources without losing their independent validity and provenance.

## Display frames are not world recomputation commands

The display surface may need a new composed image every refresh. That does not mean every contributing bucket needs a new representation.

At each display opportunity, Visualize should:

1. Receive the current observer view plus the Renderer/host handoff identifying the Event Horizons and buckets relevant to the frame.
2. Resolve each bucket's current output and its provenance/validity state.
3. Reuse every output whose source, observer coverage, dependencies, resources, and freshness policy remain valid.
4. Execute only the work whose refresh is due or whose output was invalidated.
5. Keep the last valid output visible while a replacement is prepared.
6. Compose current near-field output with cached middle/far output and other visual layers.
7. Publish the completed image without forcing unrelated buckets to refresh.

A new display frame is therefore an **assembly opportunity**, not an instruction to redraw the world.

## Bucket output is not always a full-screen bitmap

Visualize should support several output forms, selected by the Visualize implementation rather than dictated by Renderer:

- GPU-resident geometry and instance buffers;
- particle populations and transient effect buffers;
- volumetric density/lighting resources;
- retained image tiles, atlases, impostors, or depth-aware image layers;
- derived lighting/shadow products;
- compact procedural descriptions evaluated by a GPU pass.

The composition engine may combine thousands of small visual contributions into a single image. It should batch compatible work, reuse shared resources, and avoid a managed object or CPU draw submission for every world entity. “Blit” is a useful mental model for assembling retained image regions, but not every bucket should be flattened to a color-only bitmap: geometry, depth, motion, coverage, and material/lighting data may be required for correct parallax, occlusion, transparency, and near-field transitions.

## Independent freshness, invalidation, and reuse

Each bucket's output must carry enough identity to answer:

- Which Event Horizon and bucket produced it?
- Which source and membership revision did it consume?
- Which Visualize resource/material/shader revisions did it depend on?
- For which observer pose/revision, view region, and projection is it valid?
- Which lighting, shadow, environmental-field, and other dependencies contributed?
- What coverage/depth information is available for reuse or reprojection?
- When was it produced, and what freshness policy applies?
- Is a replacement in progress, accepted, stale, or rejected?

The bucket cadence belongs to Renderer/its scheduling boundary. A far-background bucket might be evaluated on a timescale of minutes—ten minutes is a possible experiment, not a default—or only when a validity condition fails. Visualize should not invent a competing cadence. It should honor the supplied due/valid state and report what was actually reused or rebuilt.

### Invalidation is targeted

A bucket may require refresh because of:

- source content or membership change;
- an Event Horizon/bucket reassignment;
- observer translation or rotation beyond the representation's coverage tolerance;
- parallax error exceeding a defined threshold;
- newly exposed pixels or disocclusion;
- geometry, material, texture, shader, or resource revision;
- changed illumination or a dependent shadow/volume result;
- an explicit request or freshness deadline.

These causes are not interchangeable. A light change may invalidate lighting and shadows without invalidating static geometry. A near-field footstep should not force a distant skyline rebuild. A camera translation may leave a direction-only sky background valid while invalidating a world-space city image that lacks sufficient depth.

### Parallax and coverage are correctness gates

A cached image may be reused under observer movement only to the extent its representation supports that reuse. A flat color image is not a universal world cache. World-space reprojection needs depth or world-position coverage; newly exposed regions need fresh data or a valid fallback. The system must detect holes and disocclusion rather than silently stretching stale pixels across them.

The policy is: **reuse the largest correct portion, not the largest possible portion.**

### Safe replacement

Refresh into a candidate resource set. Do not overwrite the last valid output while work is in flight. Accept the candidate only if the source, membership, observer, resource, and dependency revisions still match and its coverage is adequate. If the candidate is stale or incomplete, reject it and keep the prior valid result (or a declared fallback) until a correct replacement is ready.

## The image-assembly loop

```text
Renderer: Event Horizon + named bucket assignments
                    |
                    v
       Bucket work / due / valid / invalidated
                    |
          FSM_API processing groups
                    |
                    v
       Visualize bucket materialization
       ├── geometry + instances
       ├── particles + transient effects
       ├── volumes + environmental media
       ├── lighting + shadows
       └── retained image / depth / coverage
                    |
             cache by provenance
                    |
          +---------+----------+
          |                    |
     valid cached         due / invalid
          |                    |
       reuse               build candidate
          |                    |
          +---------+----------+
                    |
          bucket-aware composition
                    |
          current host surface image
```

The image can be recomposed every display frame while the far background, static structures, distant populations, and other unchanged buckets remain resident and untouched.

## Hyper-detail belongs in local manifestation

The bucket model is what makes the hyper-detailed target plausible. Distant environment buckets can retain economical, slowly refreshed representations. Near the observer, Visualize can allocate high-frequency work to fine geometry, surface microdetail, contact dust, individual particles, volumetric smoke, light scattering, and detailed material response.

Examples:

- A footprint updates the local contact/surface bucket and spawns a nearby dust response; it does not invalidate the entire environment.
- Sweeping updates a bounded floor region and its particle/volume products; the illuminated cloud becomes visible through light interaction.
- Smoke continues evolving after its source event ends, with only affected volume regions and dependent lighting refreshed.
- A face in the interactive near bucket can resolve to pore-scale detail when the asset and hardware budget support it.
- A distant skyline remains cached until parallax, content, lighting dependencies, resource revisions, or its declared freshness policy require new work.

The visual effect may be represented by a coarse distant plume and a detailed local volume at the same time, provided the two are coherent and do not double-count energy or change semantic identity.

## What exists today—and what is missing

Visualize already has useful building blocks:

- ordered draw and image-composition references in `VisualizerFrame`;
- immutable retained-image pixel payloads and dirty-rectangle copy-on-write updates;
- image-resource planning that de-duplicates payloads while preserving composition order;
- Renderer frame adaptation that preserves entity-part identity and retained-image source bucket, content/source/observer revisions, pixel extent, and layer through independent image-ID mapping;
- composition planning that validates supplied image provenance against the resolved payload on every reference, including duplicate references, while requiring one observer revision across the assembled image;
- retained-image provenance including an opaque source-bucket value, source/content revisions, and observer revision;
- CPU reference coverage reprojection that explicitly reports uncovered target pixels;
- array-first GPU workload encoding and a software-Vulkan indexed-instancing/depth/compute proof.

These are not yet the complete bucketed image-assembly pipeline. In particular:

1. The current Renderer `RenderFrame` / `RenderDrawCommand` adapter does not yet carry explicit Event Horizon identity and named bucket identity through to each Visualize work batch. The current representation enum is not a substitute for that classification.
2. The current retained-image descriptor has an opaque source-bucket number but no complete horizon/bucket revision contract or generalized multi-bucket validity state.
3. The current image resource planner is a CPU snapshot planner; it does not own a persistent GPU-resident bucket cache or execute a complete multi-layer image compositor.
4. Current coverage reprojection is a CPU reference grid, not a production depth-aware GPU reprojection/disocclusion path.
5. No end-to-end proof yet shows a distant bucket reused across many display frames while a near bucket updates, followed by targeted parallax and source invalidation.
6. The hyper-detailed dust, smoke, and face-scale workloads still need their own visual and performance evidence.

The Renderer-side handoff requirement is tracked in [Renderer issue #29](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29). Renderer has now published a **design proposal**, [Observer-to-frame bucket provenance contract](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/OBSERVER_FRAME_BUCKET_CONTRACT.md) at commit [`6f8e34c`](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/6f8e34c57b90141ab97dfbfc90c61a789f436ac7). It proposes an immutable batch around one shared `RenderFrame`, with observer/horizon/bucket identities, independent source/observer/membership revisions, explicit refresh/reuse/invalidated/pending disposition, and frame-local command association. **This is not a public API and is not implemented.** The live Visualize adapter remains unable to consume authoritative horizon/bucket provenance until Renderer settles command ownership/overlap and disposition lifecycle, adds the contract types, and proves the acceptance cases. Visualize must consume that authoritative classification rather than invent a second policy.

## Proof ladder

1. **Bucketed assembly reference proof:** create far, middle, and near buckets with stable identities; compose them into one image while preserving source and layer provenance.
2. **Reuse proof:** advance display frames while far/middle source revisions remain unchanged; prove their output is reused and only near work is rebuilt. Record refresh and reuse counters.
3. **Targeted invalidation proof:** change one near source and prove unrelated buckets remain valid; then change a dependent light and invalidate only affected lighting/shadow outputs.
4. **Parallax proof:** move the observer through controlled translations and rotations. Reuse cached coverage within tolerance; trigger a refresh or valid reprojection when parallax/coverage thresholds are crossed. Verify disocclusion holes.
5. **Scale proof:** compose thousands of visual contributions from batched arrays and shared resources. Report allocations, bytes transferred, cache residency, CPU scheduling time, GPU stage time, and frame-time percentiles on named hardware.
6. **Environmental detail proof:** add footstep/sweeping dust and illuminated smoke volumes to the near bucket while the far environment remains cached.
7. **Face-detail proof:** demonstrate pore-scale close inspection without inflating distant work.

No ten-minute refresh interval, thousand-item throughput, GPU performance improvement, or production-ready cache is claimed until a reproducible proof measures it.


A Renderer image-composition reference carries source-bucket identity, content/source/observer revisions, pixel extent, and layer independently from the frame's source revision. The Visualize adapter maps image IDs through a separate namespace mapper and preserves that metadata. The retained-image planner checks every metadata-bearing composition against the resolved payload descriptor, even when a repeated image identity reuses an existing resource index; legacy identity/layer-only compositions remain supported without asserting provenance. This is a CPU consistency guard, not pixel composition or GPU evidence.

The current CPU resource-planning path now has a deterministic scale regression: `VisualizerBucketedImageAssemblyTests.ImageFramePlanner_PlansOneThousandBucketContributionsAndDeduplicatesRepeatedComposition` plans 1,000 retained-image contributions across 10 opaque source buckets and verifies repeated compositions reuse the same planned image resources. This proves CPU-side resource-plan cardinality and order/deduplication only; it does **not** rasterize/composite 1,000 images, prove GPU residency, or measure performance.


## Renderer handoff design proposal — 2026-12-14

Renderer `development` now documents a proposed immutable observer-to-frame bucket batch in [OBSERVER_FRAME_BUCKET_CONTRACT.md](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/OBSERVER_FRAME_BUCKET_CONTRACT.md), commit [`6f8e34c`](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/6f8e34c57b90141ab97dfbfc90c61a789f436ac7). The proposal matches the Visualize consumer boundary: one shared immutable `RenderFrame`; stable observer, Event Horizon, and bucket identities; distinct source, observer, and membership revisions; immutable work disposition; and frame-local command association. Renderer retains classification and scheduling policy; Visualize retains visual realization, output caching, and backend execution.

This is a design proposal only—not a public API, implemented adapter, or permission to fabricate Visualize-side identities. Before the consumer can wire `VisualizerBucketCache<TPayload>` to live Renderer batches, Renderer must settle command ownership/overlap/omission semantics, disposition lifecycle (especially pending versus completed refresh), stale-source/observer rejection, and the acceptance tests in the proposal. The CPU cache remains a publication primitive; no live frame-batch reuse proof, GPU-resident compositor, depth-aware parallax/disocclusion, or near-field environmental effect proof is implied.


## Renderer proposal clarification — 2026-12-14

Renderer has now clarified the four consumer questions raised in Visualize issue #63 (Renderer issue #29 comment [7687872614](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29#issuecomment-7687872614)). The proposal now specifies:

- Every command in a publishable batch belongs to exactly one bucket record. Overlap and unassigned commands are rejected; an intentionally empty bucket has an explicit zero-command association.
- The five mutually exclusive dispositions are `refresh-required`, `pending-preparation`, `refreshed`, `valid-reuse`, and `invalidated`. Only `refreshed` and `valid-reuse` records may contribute commands to a publishable batch. Ticket issuance is not completion; failed, cancelled, partial, and pending preparation are not publishable.
- A batch is atomic across one source revision and one observer revision. Any stale included record rejects that batch; a narrower rebuilt batch must not be represented as a complete world snapshot without an explicit completeness contract.
- Moving a member invalidates both old and new membership generations. An intentionally empty bucket is valid only after successful preparation of that empty result.

This closes the design questions, not the implementation gate. Renderer still labels the contract a proposal, not a public API. Visualize must wait for upstream acceptance tests and implemented immutable batch types before wiring the CPU publication cache to live Renderer output. The existing cache's local refresh publication gate is not a substitute for Renderer batch atomicity, command ownership validation, or host preparation lifecycle.



## Upstream policy-to-bucket composition gate — 2026-12-14

Renderer's latest implementation checkpoint is [`c081444`](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/c081444a079806a409e8faa7295f3d6e1d245f7c). Its exact-head build/test/package, CiAi evidence, and Sith Policy workflows passed. The source change corrects a bucket-membership regression assertion to compare the accepted-refresh metric delta rather than a hard-coded lifetime total; it does not publish the Visualize handoff API.

Renderer issue [#29](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29) now records two distinct upstream gates:

1. **Observer/frame bucket batch:** implement and acceptance-test the immutable batch described above, including exact-one-bucket command ownership, explicit empty buckets, mutually exclusive dispositions, atomic source/observer revisions, and old/new membership invalidation.
2. **Representation-policy composition:** define how the multidimensional candidate returned by `DeterministicRepresentationPolicy` maps into the `RepresentationTarget` floor and the horizon/bucket selected by `ObserverRepresentationCoordinator`. The mapping must preserve the component-wise fidelity floor when budgets reject every candidate, define a no-selection result that issues no replacement work and does not silently lower fidelity, and carry observer/source revision validity through the refresh handoff. Host-supplied cost estimates remain estimates, not measured GPU costs.

These are Renderer-owned semantics. Visualize must not reconstruct the mapping from representation enums, distance, command order, or local categories. The first gate enables a trustworthy consumer adapter and bucket-cache publication; the second ensures that the upstream selection policy feeding that adapter preserves its stated fidelity and no-selection guarantees. They may share acceptance fixtures, but neither is implemented by the Visualize cache.

The next Visualize implementation slice remains: consume the published immutable batch read-only; validate command partition, identity, disposition, and revision atomicity; stage all bucket candidates for one batch; publish a coherent composition only after the complete batch validates; and prove near-bucket refresh with unaffected far-bucket reuse. Keep the current per-bucket cache primitive distinct from that future frame-atomic coordinator until those tests pass.

## Frame-level observer coherence — 2026-12-14

The CPU retained-image frame planner now rejects a composition that combines payloads produced for different observer revisions. Independently refreshed source buckets may legitimately carry different source-content revisions, but they cannot be spliced into one apparently current image when their observer snapshots differ. The planner still resolves each unique image once and preserves back-to-front composition order. This is a CPU metadata/publication guard only: it does not create the missing Renderer observer/horizon/bucket batch, perform reprojection, or claim GPU composition.

## Atomic retained-image snapshots — 2026-12-14

The built-in `VisualizerRetainedImagePayloadStore` now implements `IVisualizerImageFrameSnapshotProvider`. The frame planner asks it for all distinct image identities in one operation; the store captures those immutable payload references while holding its update lock. A frame therefore cannot accidentally combine an earlier payload for one image with a later payload for another merely because a patch/replacement landed between per-image lookups. The existing observer-revision coherence check still applies after snapshot capture.

Custom providers may implement the same optional snapshot interface to supply equivalent atomicity. Providers that implement only `IVisualizerImageResourceProvider` continue to use per-image lookups; callers remain responsible for serializing updates across planning when they require a multi-image atomic snapshot. This is CPU-side metadata/payload consistency, not GPU synchronization, Renderer batch atomicity, or a compositor.


## Frame-level bucket availability snapshot

`VisualizerBucketFrameSnapshot<TPayload>` turns one authoritative request vector and one atomic `VisualizerBucketCache.GetSnapshot` result into an immutable, request-ordered frame view. Every position is explicitly `Current`, `StaleFallback`, or `Missing`; duplicate requests remain duplicate positions. The capture rejects mixed observer revisions, mismatched Event-Horizon/bucket identity, inconsistent current claims, and request/output cardinality mismatches.

The summary distinguishes `HasAllOutputs` from `IsFullyCurrent`: a complete set may still contain stale fallback outputs while replacements are prepared. This preserves visibility/continuity information without claiming those stale outputs have adequate coverage for the new observer pose. The next compositor must validate depth/coverage and disocclusion before treating a fallback as safe to reuse.

This is a CPU-side frame-assembly contract and metrics surface only. It does not ingest Renderer batches, schedule refreshes, compose pixels, prove GPU residency, or decide whether a stale fallback can be reprojected.


## CPU reference pixel reprojection — 2026-12-15

`VisualizerRetainedImageReprojector` now applies the existing world-space coverage mapping to immutable retained RGBA8 pixels. It copies the nearest-depth source sample into each covered target pixel, respects padded source row pitch, and leaves disoccluded/uncovered target pixels transparent. The returned `VisualizerReprojectedImage` retains the original source descriptor and exposes the coverage map and completeness count.

The focused tests cover identity-view preservation, translated-view disocclusion, nearest-depth overlap, padded rows, source immutability, and extent mismatch. This is a deterministic CPU reference implementation, not a GPU compositor, temporal reprojection benchmark, or physical-GPU proof. It is not yet wired to the missing authoritative Renderer frame-batch contract.


## CPU reference retained-image composition — 2026-12-15

`VisualizerRetainedImageCompositor` now composes already-projected retained-image layers into a deterministic RGBA8 CPU reference image. It sorts layers by ascending back-to-front layer value (preserving caller order for ties), performs source-over alpha blending in linear light after sRGB decoding, and returns the result encoded as sRGB. Its coverage result is the union of source coverage maps, so transparent-but-covered samples remain distinguishable from disocclusion holes. Every layer must share the same target extent and observer revision; source descriptors remain available in composition order.

This closes the pixel-composition step between per-image reprojection and a future backend compositor. It is not GPU composition, cross-layer depth testing, a persistent GPU bucket cache, physical-GPU performance evidence, automatic refresh scheduling, or a live Renderer-fed frame pipeline.
