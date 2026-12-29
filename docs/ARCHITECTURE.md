# Visualizer Architecture

## MicroBundle delivery and runtime composition

Visualize and Renderer are runtime capabilities composed by FSM_COS as MicroBundles, not NuGet capability packages. Ordinary NuGet packages remain permissible for unrelated implementation dependencies, but they must not replace portable capability identity, exact-version artifact retrieval, integrity verification, or runtime composition. See the [Visualize MicroBundle guide](MICROBUNDLE.md) and [repository-backed AnyApp integration issue #49](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/49).

The Renderer source `ProjectReference` in the adapter project exists only to compile and test the narrow adapter contract. It is not a runtime dependency resolver or evidence of FSM_COS composition. Repository/host infrastructure owns artifact retrieval and materialization; FSM_COS owns dependency closure, local runtime-handle resolution, load order, and composition; Visualize owns capability behavior and presentation execution.


**Status:** The architecture has executable backend-neutral contracts, CPU/SVG integration proofs, and an optional native Vulkan path with pixel-verified indexed instancing, order-independent depth occlusion, and same-queue compute-to-render on Mesa lavapipe (software Vulkan). A Laboratories-backed semantic scene also preserves three fixture identities through Visualize scene/frame/resource/workload contracts and verifies the resulting pixel outputs. These are bounded software-Vulkan correctness proofs—not physical-GPU performance, a live Renderer-driven Vulkan scene, or AnyApp host-window presentation. See the [current StoryBuilder evidence handoff](STORYBUILDER_HANDOFF.md) and [Vulkan proof record](GPU_NATIVE_VULKAN_DEVICE_PROOF.md).

## 1. Why this project exists

Renderer and Visualizer solve different problems.

Renderer asks: *Which Event Horizon and named processing bucket does this observer-relative work belong to, and is that bucket due, valid, or invalidated?*

Visualizer asks: *How do we manifest the contents of those buckets and assemble the current image while reusing every still-valid result?*

This separation is important to the Workshop's core hypothesis: reduce cost by reducing unnecessary computational detail before drawing, then execute the remaining parallel presentation work efficiently.

## 2. Data flow

~~~text
Authoritative Experience state
        |
        v
FSM_API: stateful coordination and scheduled evaluation
        |
        v
Gesture procedures / evaluated pose data
        |
        v
Renderer: Event Horizon + named bucket classification
        |
        | bucket membership + due / valid / invalidation state
        v
FSM_API: schedule horizon work, dependencies, cadence, invalidation
        |
        v
Visualizer contracts
  - bucket inputs and source provenance
  - batched visual arrays / resource revisions
  - retained bucket outputs and image composition
  - device capabilities / execution diagnostics
        |
        v
GPU backend
  - reuse valid distant representations
  - upload changed arrays
  - compute / graphics passes
  - synchronization and composition
        |
        v
Host surface -> pixels
  - AnyApp + WPF first
  - browser + WebGPU path
~~~

This is the intended responsibility flow, not a claim that all stages are implemented. Renderer classifies work by Event Horizon and bucket; it does not prescribe the visual implementation. FSM_API coordinates stateful work and scheduling; Visualizer materializes bucket contents, reuses valid output, and composes the image.

### Event Horizons as the work boundary

Event Horizons are observer-relative computational boundaries, not simply conventional mesh LOD bands. They determine which representation is required and how often it needs evaluation. A far horizon may retain a valid cached representation while near horizons change every frame. A horizon's representation can be a texture, impostor, mesh/instance buffer, or another suitable cached form; it does not have to be a separate full-screen image.

The intended per-frame sequence is:

1. Determine observer/camera state and receive Renderer’s Event Horizon + named bucket assignments and validity signals.
2. Use FSM_API processing groups to coordinate dependencies and execute only due bucket work.
3. Let Visualize choose the visual realization for each bucket's contents; do not push that decision back into Renderer.
4. Reuse valid bucket outputs; prepare replacements separately and publish only when source/dependency/observer coverage is still correct.
5. Assemble the current image from thousands of batched visual contributions plus retained near/middle/far results; do not rebuild unchanged distant work just because a display frame is due.

Cache invalidation must account for relevant world changes, observer movement/orientation, resource revisions, lighting, and horizon-specific freshness rules. Lighting and shadows are independent work domains: a changed light may invalidate affected lighting and shadow results without rebuilding unrelated geometry or valid distant horizons. Each domain can have its own freshness policy, subject to dependency-driven refreshes when correctness requires it. The implementation must define and test these rules; distance alone is not a sufficient invalidation policy. See [Physics-based lighting, shadows, and extensible math](LIGHTING_AND_SHADOWS.md).

**Hyper-Detailed Visualization Pipeline:** this is the intended quality model for the perception-to-presentation path. Renderer classifies work into Event Horizons and named buckets; Visualize determines the visual realization and concentrates geometry, material, particle, volumetric, and lighting work where it is valuable, while reusing economical distant bucket outputs. Contact-driven dust, light-revealed airborne particles, expanding smoke volumes, and face-scale surface detail are target workloads—not current end-to-end capability claims. Domain and Physics owners remain authoritative for causes and physical consequences; a visual approximation or quality reduction must not change world truth. The [hyper-detailed visualization specification](VISUAL_EFFECTS_AND_GPU_DOMAIN.md#15-hyper-detailed-visualization-concentrate-fidelity-around-the-observer) and [Bucketed Image Assembly](BUCKETED_IMAGE_ASSEMBLY.md) define the proof ladders.

**Role separation:** FSM_API is the stateful coordination/scheduling layer, not the GPU rasterizer. The GPU performs data-parallel arithmetic and graphics work suited to it. The backend should receive batched arrays and compact work descriptions, not require one managed wrapper or draw submission per world entity. The optimization target is the complete perception-to-presentation path, including cache reuse and final composition.

## 3. Ownership boundaries

| Concern | Owner |
| --- | --- |
| World identity, soldier history, ranks, medals, equipment, orders | Experience / domain |
| Stateful procedure and schedule | FSM_API and domain procedure |
| Ideal physical procedure, pose sequence, transition mathematics, bounded variation | Gestures capability (proposed package) |
| Observer-relative Event Horizon + named bucket classification and refresh/validity policy | Renderer |
| Resource descriptions, GPU execution, frame submission, backend diagnostics | Visualizer |
| Native window, input lifecycle, application startup | Host |
| Composition and capability assembly | FSM_COS |

These are conceptual ownership boundaries. They do not require every concept to become a separate assembly immediately.

## 3.1 SVG output ownership and adapter boundary

SVG is a possible output format for Visualize, not a GUI-only concept. Visualize owns the mapping from its visual scene data—geometry, transforms, materials, and frame/draw descriptions—to a visual output representation. It may serialize that representation to SVG for documentation, inspection, previews, or other host-neutral output without requiring GUI's semantic control tree.

GUI and GUI.SVG have a different responsibility. GUI owns the platform-neutral semantic presentation tree and interaction-oriented contracts; GUI.SVG adapts that tree to SVG when a semantic GUI surface needs an SVG manifestation. It remains a reusable, optional adapter and must not be removed merely because Visualize gains its own scene-to-SVG path.

The current `GuiSvgVisualizerBackend` is an integration proof, not the final ownership boundary: it resolves Visualizer resources and draw commands, projects triangles on the CPU, constructs GUI nodes, then delegates XML serialization to GUI.SVG. Keep that path working while a Visualize-owned scene-to-SVG representation and serializer are implemented and tested independently. Do not change the public `IVisualizerBackend` contract just to establish this path.

| Path | Responsibility |
| --- | --- |
| Visualize scene/frame → Visualize SVG output | Visual scene primitives and resource/draw descriptions to deterministic SVG |
| GUI semantic tree → GUI.SVG | Semantic UI nodes, attributes, accessibility and declared animation to SVG |
| Renderer → Visualize | Event Horizon + named bucket assignments and handoff provenance; not visual treatment or SVG element serialization |
| Host | Owns surface lifecycle and decides how/where emitted output is presented |

The two SVG paths can coexist. Do not copy GUI.SVG's entire semantic vocabulary into Visualize or introduce a shared package pre-emptively. Extract a low-level shared utility only if real duplication is demonstrated and the dependency graph remains acyclic. CPU-generated SVG is not evidence of GPU execution, browser interactivity, or that an output was presented; capability reports and documentation must keep those claims separate.

## 4. Resource identity and lifetime

Renderer commands identify geometry and materials by RenderResourceId. Visualizer currently defines its own VisualizerResourceId and VisualizerFrame so its core can build and evolve independently of the Renderer package release cadence. A GPU backend must not assume that an ID is a raw device pointer or that the ID alone describes all required data.

Visualizer needs a resource-provider boundary that resolves logical IDs to immutable or versioned resource descriptions. A backend can then map those descriptions to native GPU objects and maintain a device-local cache.

Resource identity must be stable enough for caching, but device resources must be disposable. On device loss or backend replacement, GPU allocations can be recreated from the resource provider and source assets.

Resource revisions, ownership, eviction, upload staging, and residency policy are still design work. Do not turn the initial registry into a permanent content-pipeline API without evidence.

## 4.1. Browser submission envelope

The browser submission exporter is a transport boundary, not a GPU-resource registry. It resolves and validates the frame against the host-owned resource provider, then serializes logical geometry, material, and instance snapshots together with source provenance. The established `visualize.browser-submission.v1` envelope remains the sole supported browser submission contract. It preserves draw-level entity and part identity; do not introduce a parallel schema or identity-sidecar version. The envelope contains CPU-side descriptions and logical IDs, not native device handles.

This is a serialization and validation boundary. It does not imply that the browser has uploaded the payload, that WebGPU has executed it, or that a frame has been presented. Those are separate backend and host responsibilities.

### Per-instance semantic identity

The v1 envelope may include an optional `identityMap` on an instance resource. When present, it is slot-aligned with that resource's `values` array: each entry carries the semantic entity ID, part ID, supported Renderer representation, and optional source-defined `semanticRole` for the corresponding instance. IDs that may exceed JavaScript's safe integer range are serialized as exact decimal strings. The map is accepted only when its length matches the instance values and every identity is valid. Ordinary draw commands also carry an optional `semanticRole`. Older producers may omit the field; consumers must preserve it when present and must not infer a missing role from geometry or material IDs.

The exporter derives this map only when the source frame proves a complete, unambiguous one-to-one mapping: every instance slot is covered by exactly one single-instance command, with no overlap or out-of-range range. Grouped draws, partial coverage, and ambiguous mappings omit the entire optional map rather than publishing guessed or partial identities. Consumers must continue to accept older v1 submissions without the map; absence means per-instance identity is unavailable, not that the draw-level identity should be copied onto every instance.

The browser backend may coalesce adjacent compatible instanced commands, but diagnostics retain the original source-command indices and ordered instance identities. Coalescing is allowed only when the resource, geometry/material revisions, indexed-draw parameters, representation, world transform, contiguous instance ranges, and available identity maps are compatible. This keeps batching an execution optimization rather than a semantic rewrite.


## 5. Frame contract

A frame contains observer-relative view data and an ordered snapshot of draw commands. The backend is responsible for translating that snapshot into supported GPU work.

The current Renderer command model includes geometry and material IDs, world transform, index count, first index, base vertex, and a legacy conceptual representation enum. It does not yet carry explicit Event Horizon and named bucket identity through the frame adapter. It also does not provide vertex buffers, textures, shaders, material parameters, or a native surface. Visualizer therefore must not claim that accepting a RenderFrame alone is enough to draw it. The required bucketed consumer contract is tracked in [Renderer #29](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29) and [Visualize #63](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/63).

The initial contracts introduce a resource-provider interface and backend capability report. The first concrete backend must define and validate:
- geometry layout and index format;
- material/shader mapping;
- resource upload and revision behavior;
- unsupported representation handling;
- frame synchronization and presentation;
- device loss and cleanup.

## 6. Backend and host are different axes

A graphics backend is not the same thing as a host adapter.

The backend handles device, queue, resources, shader/pipeline execution, and synchronization. The host adapter connects the backend to a WPF window or browser canvas and handles resize, DPI/device scale, focus/input coordination, lifecycle, and presentation integration.

A native Windows backend may be the first implementation. The browser path should use browser-exposed APIs—most plausibly WebGPU—rather than pretending that native Direct3D/Vulkan handles can cross into the browser.

The public contract must expose capabilities instead of assuming every backend supports every feature. It must also avoid becoming a lowest-common-denominator that prevents GPU-driven techniques where available.

## 7. Gestures are procedures, not baked animation clips

Gesture definitions describe a physical action through poses and mathematical transitions. They may be provided by the capability that owns the interaction, such as a vehicle providing its own cockpit-entry procedure.

Visualizer must not decide what “enter cockpit” means or own the state machine for climbing into a vehicle. It consumes evaluated presentation data: transforms, pose selections or palettes, blend/progression values, and per-instance variation. The exact canonical pose schema belongs in the Gestures design, not in the graphics backend.

The GPU may evaluate a shared Gesture over many entities when its mathematics and constraints are data-parallel. Context-sensitive decisions, collision resolution, FSM transitions, and authoritative state changes remain outside a GPU visual result unless a deliberate deterministic contract says otherwise.

## 8. Event Horizons apply before and during presentation

Renderer assigns observer-relative work to Event Horizons and named buckets, with independent due/valid/invalidated policy for each bucket. The Renderer handoff should not prescribe the visual form. Visualize decides how each bucket's content becomes a visual resource and may use instancing, compact buffers, GPU culling, compute-generated detail, retained image regions, depth/coverage-aware reprojection, or indirect drawing when supported and measured. See [Bucketed Image Assembly](BUCKETED_IMAGE_ASSEMBLY.md) and the CPU-side [Bucket Cache Publication](BUCKET_CACHE_PUBLICATION.md) contract.

## 9. Lighting and other independently scheduled visual domains

Visualize must leave room for physically grounded lighting: explicit light-source data, intensity and falloff conventions, surface response, occlusion, and atmospheric effects. The selected backend determines which calculations and approximations it can execute; it must not redefine the meaning of the world’s light sources. Lighting and shadow work should be independently describable and schedulable per applicable Event Horizon, with dependency-aware invalidation and capability-driven alternatives.

The architecture also leaves room for optional math implementations, LUTs, polynomial approximations, ray tracing, and baked lighting. These are possible capabilities, not mandatory dependencies or present performance claims. Native math may outperform a LUT; select optimizations only after measuring the actual workload and error. Detailed design and incremental proof plan: [Physics-based lighting, shadows, and extensible math](LIGHTING_AND_SHADOWS.md).

## 10. Non-goals

Visualizer is not:
- a new game engine or world simulation;
- an authoritative soldier database;
- an FSM replacement;
- the owner of Gesture semantics;
- a WPF-only control toolkit;
- a requirement that every entity have a CPU object updated every frame;
- a claim that “GPU accelerated” automatically means fast.

## 11. Architectural invariants

1. The Experience remains authoritative.
2. GPU state is derived, disposable, and rebuildable.
3. Renderer owns observer-relative Event Horizon and named bucket classification; Visualize owns the visual manifestation.
4. Gestures own procedural motion meaning; Visualizer consumes evaluated motion.
5. Host-specific APIs do not leak into the backend-neutral contract.
6. Backend-specific features are capability-reported, not silently assumed.
7. Performance claims require repeatable measurements on stated hardware and workload.
