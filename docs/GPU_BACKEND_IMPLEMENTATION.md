# GPU Backend — First Vertical Slice

**Owner:** Visualize  
**Branch:** `development`  
**Purpose:** Turn the existing frame/resource contracts into a verifiable, interactive GPU presentation path without confusing CPU/SVG proofs with GPU rendering.

## Browser submission envelope v1 — transport, first WebGPU consumer, and host harness

**Implementation:** `src/GPU/VisualizerFrameSubmissionExporter.cs`  
**Tests:** `tests/TheSingularityWorkshop.Visualize.Tests/VisualizerFrameSubmissionExporterTests.cs`  
**Schema identifier:** `visualize.browser-submission.v1`

The new exporter accepts an immutable `VisualizerFrame`, an `IVisualizerResourceProvider`, and a backend-neutral `VisualizerFrameProvenance`. It calls `VisualizerFrameResolver.Resolve` before serialization, so missing geometry/material/instance resources and invalid index, base-vertex, or instance ranges fail before a consumer sees the envelope. Commands remain in frame order. Referenced resource snapshots are emitted once per logical resource ID and retain their caller-managed revisions.

The JSON envelope contains:
- source ID, source revision, and optional opaque revision token;
- observer position, view matrix, and projection matrix;
- ordered draw commands with logical resource IDs, world transform, index/base-vertex ranges, instance range, representation, and semantic entity/part IDs;
- position-only XYZ float32 geometry plus uint32 indices;
- linear-space material color and double-sided flag;
- complete instance transform/tint snapshots;
- retained-image composition identities and their bucket/content/source/observer revision metadata.

**Wire layouts:** matrices are serialized as System.Numerics row-major `M11..M44` float arrays. A browser consumer using WGSL column-vector multiplication can place those 16 values directly into a column-major `mat4x4`; the resulting transpose preserves System.Numerics row-vector transform semantics. Geometry v1 is `position.xyz.float32`; indices are `uint32`; instances are `matrix4x4.row-major.float32+rgba.float32`. Materials use linear RGBA. The first layout intentionally does not transmit normals, UVs, or per-vertex colors. Retained-image entries carry identity/provenance only; their pixel payload remains a host-resolved resource.

**What this proves:** deterministic, validated CPU-side transport from the existing frame/resource contracts into a versioned browser-facing envelope, with semantic identity and provenance preserved. A separate browser-side decoder now validates the v1 envelope's schema, source provenance, finite transforms, unique logical resource IDs, resource references, indexed ranges (including base vertex), instance ranges, and retained-image metadata before the browser WebGPU adapter consumes it. It returns a detached, deeply immutable snapshot: nested arrays and plain objects are recursively copied and frozen, so caller mutation after validation cannot invalidate checked ranges or provenance. Values in declared float32 layouts are checked after `Math.fround` conversion, so finite JavaScript doubles that overflow the declared GPU representation are rejected before upload. Non-plain object values are rejected at this JSON boundary. Its JavaScript JSON boundary currently rejects identifiers outside the safe-integer range rather than risk silently aliasing 64-bit IDs.

**Implemented browser WebGPU slice:** `samples/ArrayFirstWorkload/WebGpuRunner/browser-webgpu-backend.mjs` now consumes the detached immutable v1 snapshot with a host-supplied device, already-configured `GPUCanvasContext`, and surface format. It creates WGSL pipeline variants for opaque/transparent and single-/double-sided materials, writes world/view/projection matrices and linear material color into per-command uniform buffers, uploads geometry into revision-aware vertex/index buffers, creates/resizes a shared depth attachment, and submits every ordered indexed non-instanced command in one render pass. Transparent materials use alpha blending without depth writes; command order is preserved, so the frame producer supplies transparent commands back-to-front. The backend returns per-draw source/resource/entity/part diagnostics. `dispose()` releases only Visualize-owned buffers; it does not destroy the host device or unconfigure the context. Mocked-WebGPU regression tests cover draw arguments, revision reuse/replacement, unsupported instancing, and cleanup.

**Browser host and exporter integration:** `samples/ArrayFirstWorkload/FrameEnvelopeGenerator` creates a deterministic `VisualizerFrame` and resource catalog, then writes JSON using the real `VisualizerFrameSubmissionExporter`. `samples/ArrayFirstWorkload/WebGpuRunner/visualizer-frame.html` is a runnable host page that accepts that exporter output, obtains/configures its own WebGPU device and canvas context, and calls the Visualize backend for every ordered command. CI generates the C# envelope, parses that exact file through the browser decoder, verifies source/entity/part identity and the indexed range, and uploads the JSON artifact. This proves C# exporter → browser decoder integration and supplies a browser-run harness. A separate `browser-webgpu-smoke.mjs` Playwright harness launches Chromium under Xvfb and explicitly selects SwiftShader for both the WebGPU Vulkan adapter and ANGLE compositor. It enables the unsafe software-WebGPU path for this trusted CI fixture, loads the generated file through the HTML host, waits for a successful submission, and captures the canvas as a PNG plus a machine-readable browser evidence record. **Verified:** Visualize `development` commit `6115fb538fe4a681d00831edcd5b063d8725b70d` passed the complete Build and test workflow [#50207155483](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50207155483), including the headless Chromium WebGPU pixel-capture step and successful upload of artifact `visualizer-browser-webgpu-pixel-proof` (artifact ID `17187451984`). This is SwiftShader/software-WebGPU correctness evidence, not physical-GPU performance or a live Renderer-driven ConstructorBots scene.

**What this does not prove until the corrected smoke job passes and its artifact is inspected:** a successful browser-run/pixel artifact on the current source head or a native GPU readback; that a live Renderer-adapted frame has traversed the browser GPU path; instanced draws; retained-image pixel payload resolution; device-loss recovery; FPS host lifecycle; density-aware overlap compositing; or physical-GPU performance. Resize-driven depth-texture recreation is covered by mocked regression tests but still needs browser/device evidence. The current slice clears the target and draws all ordered non-instanced commands with depth testing and alpha blending for transparent materials. The decoder/backend do not manufacture Renderer bucket identities or refresh dispositions. Starbase 01 remains a separate procedural WebGPU scene, and the Array-First runner remains a separate shared-array workload sample; neither is wired to this envelope.

The next evidence slice is to make the corrected Xvfb/SwiftShader Chromium run green and inspect its canvas PNG/evidence artifact. Then add a browser pixel assertion or GPU readback, and expand to instancing, retained-image payload resolution, density-aware pose/trail compositing, and tested device-loss lifecycle. Do not count mocked API calls or the C#→decoder contract test as GPU pixel evidence. Keep the host responsible for canvas/device acquisition, camera/input/focus/resize/disposal coordination and keep Renderer responsible for observer-relative policy.

---

## Current baseline

Visualize already defines geometry, materials, resource IDs, draw commands, views, frames, a public `Visualizer.RenderAsync(frame)` entry point, and a GUI.SVG integration. The repository also generates a perspective-projected 3D mesh proof from C#.

These are valuable contract and projection proofs. The browser module now adds a deliberately narrow ordered multi-command GPU submission slice with a shared depth attachment and alpha blending for transparent materials. It is still not a general-purpose renderer: the SVG path remains CPU-side, the perspective sample uses painter ordering, and the browser frame backend does not yet support instancing, retained-image pixel payloads, general clipping proofs, density-aware pose/trail compositing, or a native surface.

## Graphics API strategy: own the renderer, not a hardware driver

**Decision:** Visualize owns the rendering model and backend contract. DirectX is not a required dependency of Visualize core and is not allowed to leak into Renderer resource, scene, or observer contracts. We will write and own the Workshop's GPU execution backend; we will not attempt to replace vendor kernel drivers or write a hardware driver from scratch.

These are different levels of the stack:

- **Ours:** frame interpretation, resource revision tracking, upload policy, batch construction, shader/pipeline definitions, render passes, diagnostics, lifetime rules, and the Renderer-to-Visualize handoff.
- **Platform adapter:** the narrow API binding that creates a device/surface and submits commands. It stays behind the backend boundary and can be replaced.
- **Hardware driver:** supplied by the device/platform vendor. Reimplementing this is not a sensible first milestone for an independent renderer.

Follow [GPU Backend Architecture](GPU_BACKEND_ARCHITECTURE.md): choose by host compatibility and actual device capabilities, never by GPU vendor or browser brand. A native host may use Vulkan or another suitable native backend; a browser host uses browser-provided WebGPU where available, with the browser/runtime handling its internal platform choice. Visualize owns the shared work/resource semantics; backend adapters report capabilities and retain access to API-specific extensions. Do not force every backend into a lowest-common-denominator contract, and do not leak API types into core.

The next proof must answer these questions with a source-backed articulated scene and a real browser surface before we commit to a larger API surface:

1. Can the native backend create a real surface on our supported desktop host without requiring a DirectX-specific Visualize contract?
2. Can it consume the existing `VisualizerFrame` and `VisualizerResourceCatalog`, including indexed geometry, materials, transforms, and `BaseVertex` semantics?
3. Can it draw to a depth-tested surface, report its backend/device, and release every owned resource on disposal?
4. Can the browser implementation consume the same frame/resource concepts without adding browser APIs to the core assembly? The first multi-command depth-tested browser proof now exists; the next gate is a real source-backed articulated scene and pixel-level occlusion evidence.
5. Can CI test resource preparation, ordered multi-command submission, depth attachment lifecycle, transforms, and lifetime without pretending that a mocked test produced GPU pixels?

Do not choose an API because it is familiar, and do not add a second backend merely to make a diagram look cross-platform. Build the smallest real native proof, measure the integration and maintenance cost, and keep the browser path as a separate host adapter. If Vulkan surface integration proves disproportionately expensive for the intended host, record the measured obstacle and compare alternatives before changing this decision.

## Native backend experiment: validate the architecture, not a vendor

**No permanent graphics API or binding is selected.** The isolated Direct3D 12 sample is a compile-verified reference experiment only; ADR-0004 explicitly says not to extend it by default. Coordinate [Visualize.GPU foundation PR #15](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/pull/15) with [shared array-first workload PR #6](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/pull/6); neither is complete by itself.

The first policy-to-upload bridge is now drafted across [Renderer trace PR #21](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/pull/21) and [the shared array-first workload PR #6](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/pull/6). Renderer exports a deterministic trace from its actual observer coordinator and bucket policy; the WebGPU runner can optionally replay that trace to decide which near/far cohort to upload or reuse. The trace generator simulates refresh completion immediately, so this is not yet a live Renderer instance, resource revision handoff, or GPU correctness proof. Do not confuse numeric ID preservation with resource contents or revision/lifetime transfer.

Use this sequence to validate the [capability-driven architecture](GPU_BACKEND_ARCHITECTURE.md):
1. Revalidate the array-first generator, byte layout, manifest counts/hashes, index bounds, and Renderer trace schema; record exact workload/source revisions.
2. Verify that trace replay maps each Renderer refresh/acceptance/reuse decision to the intended cohort update, while preserving unchanged GPU data and keeping Renderer independent of Visualize and graphics APIs.
3. Run the shared workload through Visualize's resource planner and browser WebGPU path where supported; assert known output/readback when available and report unrun hardware-dependent checks honestly.
4. Replace synthetic trace replay with a live/shared host integration that connects actual Renderer output to Visualize resource resolution and revision tracking.
5. Add explicit device/runtime/capability diagnostics and verify resource revision changes, upload accounting, disposal, and repeated initialization.
6. Implement an equivalent native consumer only after the browser workload is reproducible, comparing suitable native candidates by host compatibility, actual capabilities, correctness, deployment, and measured integration cost—not by defaulting to Vulkan or Direct3D.
7. Test offscreen readback, host presentation/resize/shutdown, compute-to-render, device loss/recreation, and physical-GPU performance as separate gates.

Keep API-specific types and handles out of Visualize core and Renderer contracts. Do not add a second windowing/event loop merely to obtain a surface. An offscreen readback proof establishes GPU rendering correctness only; it does not establish host presentation or physical-GPU performance.

## Package boundary: Visualize.GPU

**Working package name:** `TheSingularityWorkshop.Visualize.GPU` (repository/project identity: `Visualize.GPU`).

Keep the backend-neutral `TheSingularityWorkshop.Visualize` package small and graphics-API independent. Put concrete GPU execution in a separate `Visualize.GPU` implementation package that references Visualize core, never the reverse. This lets SVG, tests, and future backends continue using the same frame/resource contracts without inheriting native graphics dependencies.

Initial responsibilities of `Visualize.GPU`:

- Implement `IVisualizerBackend` using the existing `VisualizerFrame`, draw commands, and resource catalog.
- Own device selection, shader/pipeline setup, GPU buffer allocation and revision-based uploads, command submission, synchronization, and deterministic GPU-resource disposal.
- Report the actual API/device and supported capabilities; fail clearly when a required capability is unavailable.
- Keep native handles and graphics-API types private to the implementation boundary wherever practical.
- Provide a minimal executable proof that renders an indexed triangle to a real surface and records verifiable evidence.

Keep host/window integration distinct from rendering contracts. AnyApp/WPF is the first native host to validate, but WPF surface handles and window lifetime must not enter Visualize core. If the native implementation requires host-specific glue, put that glue in a narrow host adapter rather than turning the core or the GPU package into a WPF-only library. WebPage/browser rendering is a separate WebGPU host/backend path, not a reason to add browser APIs to the .NET core.

This is a package boundary decision, not a claim that the GPU backend already exists. Do not create a placeholder package or publish it until the first real surface proof, build/test lane, and lifecycle evidence are in place.

## Browser vertical slice: ordered depth-tested commands

Implement the smallest end-to-end GPU path before expanding the scene vocabulary.

1. **Choose the first host deliberately.** The repository-level integration target is **AnyApp on WPF**: its `development` project references Visualize and the Renderer adapter from source, and its `RendererDesktopProofView` is already an explicit diagnostic entry point (`--renderer-proof`). This confirms a real host and source-integration route, but not that the current Visualize path produces GPU pixels or that the desktop app was run in this work session. The existing proof view explicitly describes itself as a WPF diagnostic projection, not a GPU proof. Next, replace or complement that projection with a Visualize-backed GPU surface without moving WPF dependencies into Visualize core. Keep browser/WebGPU as a separate host implementation.
2. **Define a narrow backend boundary.** The core accepts a frame and logical resource descriptions; the backend owns device creation, buffers, pipelines, submission, presentation, and device-resource disposal. Keep native handles private to the backend.
3. **Resolve logical resources explicitly.** Geometry/material IDs must resolve through the Visualize resource catalog. Track resource revisions so unchanged geometry is not uploaded every frame. Never treat a logical ID as a native GPU pointer.
4. **Render one indexed triangle.** Use a real GPU surface and shader pipeline. Demonstrate vertex/index upload, transform handling, color/material input, and a successful frame submission.
5. **Add depth and clipping next.** Extend the proof to overlapping triangles at different depths and a triangle crossing the near plane. Assert the nearer surface wins regardless of submission order; verify clipped geometry does not explode or disappear incorrectly.
6. **Prove lifetime.** Dispose the backend and its GPU allocations deterministically. Test repeated create/render/dispose cycles and ensure resources are not retained by a static cache. If device loss/recreation is supported, make it an explicit follow-up test.
7. **Keep SVG as a diagnostic backend.** It remains useful for inspectable generated documentation, deterministic regression fixtures, and environments without a GPU. It is not the acceptance test for GPU execution.

## Required evidence

- A CI build/test job compiles the backend and runs all host-independent tests.
- A generated artifact or screenshot shows pixels produced by the GPU path, with backend/device information recorded.
- Tests cover indexed geometry, world/view/projection transforms, depth ordering, near-plane clipping, resource revision/reuse, and disposal.
- Diagnostics report submitted primitives, buffer uploads/bytes, pipeline or draw batches, frame duration, and backend identity. CPU and GPU work must both be measured; the architecture should exploit both where appropriate. Renderer remains a first-class beneficiary: its CPU-side policy reduces unnecessary work before submission, and future measured data-parallel policy/visibility/aggregation tasks may use a neutral compute-provider boundary without a Renderer → Visualize dependency.
- The sample can be run from a documented command, with no Unity dependency and no Unity types in Visualize core.
- Any unavailable hardware-dependent test is reported as skipped/not-run, never described as passed.

## Second vertical slice: a world, not a triangle

Once the triangle proof is real and repeatable:

1. Render a lit, indexed 3D mesh with a camera that can orbit and move.
2. Add a small deterministic city block with stable entity IDs and multiple building representations.
3. Drive representation selection through Renderer observer/Event Horizon policy; do not duplicate world state for plan, aerial, and first-person views.
4. Show plan, aerial, and street/FPS observation of the same world, with explicit camera/view state.
5. Demonstrate that distant detail reduction changes submitted work while preserving stable identity and that moving closer promotes the same entity to richer geometry.
6. Use the same scene model in the AnyApp desktop host and the WebPage browser host; each host owns its surface and input integration.

## Resource and composition ownership

FSM_COS may select a rendering capability, but it is not the renderer or the graphics loop. The host/adapter owns the backend instance and its cleanup. MicroBundleDomain's current contract does not itself guarantee an unload/dispose callback, so a selected rendering bundle must not silently imply GPU-resource teardown. The composition proof and the manifestation proof are separate acceptance criteria.

## Scope discipline

- Work on `development`; do not publish packages or change `master` as part of this milestone.
- Do not introduce Unity types or a graphics API into Visualize core.
- Do not claim GPU output from SVG, software projection, or a passing compile.
- Do not optimize around hypothetical city-scale performance before a real surface and measurements exist.
- Keep Renderer responsible for observer-relative work selection, Visualize responsible for presentation execution, and the host responsible for window/surface lifecycle.
