# Implementation Roadmap

This roadmap separates architectural preparation from evidence of a functioning renderer. A contract compiling is not a GPU milestone, and a working experiment does not automatically select an architecture.

## Milestone 0 — Array-first backend decision

- Verify the existing Renderer public API and package version.
- Verify AnyApp's actual WPF lifecycle and target framework.
- Record dependencies, licensing, CI, release-gate conventions, and current package/runtime footprints.
- Define the initial data-oriented workload: contiguous geometry/index arrays, revisioned instance-transform/color arrays, visibility/material indices, bulk updates, and compute output consumed by rendering. The initial backend-neutral geometry and instance-buffer contracts exist. The optional Vulkan adapter has fence-completed staging upload/readback and a pixel-verified indexed-instanced graphics path on Mesa lavapipe. A same-queue compute-to-render path and deterministic magenta-instance pixel assertion are now **verified** on Mesa lavapipe at source `f847a43dceb0b47460eab38daa122d0567ab382f` ([Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521), Vulkan job `146315602676`). The compute shader writes the first 80-byte instance record; the following indexed-instanced graphics draw consumes that same buffer, and readback emits `COMPUTE_TO_RENDER_PIXEL_PROOF=64x64:COMPUTE_MAGENTA_INSTANCE:VERTEX_INPUT_CONSUMED:SAME_QUEUE`. Physical-GPU performance and host-window presentation remain separate unproven gates.
- **Cross-domain specimen proof verified on software Vulkan:** the shared Laboratories educational fixture supplies the resistive-load, lumped-thermal-body, and electrical-meter semantic IDs; Visualize resolves them through its public scene/frame/resource/workload contracts and submits the combined workload to the existing indexed-instanced Vulkan path. [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226) passed all four jobs, including the Vulkan pixel assertions. This is an identity-to-pixel integration specimen with illustrative geometry/fixed colors, not scientific visualization of measured data or a live Renderer-driven Vulkan scene. The follow-up manifest/raw-pixel/PNG artifact implementation is verified on [Build and test #1864](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47932446102), Vulkan job `147024149514`. The workflow validated the semantic mappings and SHA-256 values, uploaded artifact `laboratory-scene-pixel-proof` (ID `16109343522`), and the downloaded bundle was inspected. It contains the manifest, three raw RGBA readbacks, and three normalized PNGs. This is Mesa lavapipe software-Vulkan evidence only.
- **Renderer-selected Laboratories specimen path implemented; exact-head CI pending:** the Laboratories-owned `LaboratorySceneSourceProjection` now supplies exact-byte SHA-256 provenance and stable scientific semantic identities. The Vulkan harness builds two source-provenanced Renderer `RenderFrame` values using the actual `ObserverDistance.Select` policy at observer X=0 and X=50, verifies the representation change, preserves entity/part identity and source revision through the Visualize-owned adapter, resolves the frame against an explicit Visualize resource catalog, and feeds the resolved draws into the existing workload encoder and lavapipe pixel proof. The workflow validates this handoff in the manifest alongside existing pixel hashes. Implementation head `8fc94a6413f648fc3db9819ebed2125888dfe0c0`; exact-head [Build and test #49436040022](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49436040022) is queued. The resource fixture now gives Interactive/Near/Distant distinct geometry resources and 9/6/3-index budgets by repeating a deterministic triangle 3/2/1 times. The selected index-work total changes from 18 to 12 when the observer moves; production LOD geometry and live host camera/scene integration remain unproven. Do not mark this gate verified until the exact-head build and artifact validator pass.
- Model Renderer Event Horizons as the first work-selection boundary: distinguish representations that are valid and reusable from those requiring recomputation.
- Define FSM_API's role in coordinating horizon processing groups, dependency order, update cadence, and invalidation; keep GPU-parallel arithmetic and rasterization in the GPU backend.
- Include camera/observer movement, near-field changes, distant-horizon cache reuse, and deliberate invalidation in the benchmark workload.
- Compare native and browser-capable backend candidates against the same conceptual workload.
- Record explicit trade-offs, evidence gaps, and the reason for the selected direction before extending any one prototype.

**Exit evidence:** checked-in array/resource workload, candidate comparison, and a backend decision record. The existing Direct3D 12 experiment does not count as a selection.

## Milestone 0.5 — Repository-backed MicroBundle composition

- Confirm/register the canonical Visualize and Renderer ontology identities and exact approved artifact versions with MicroBundleDomain and MicroBundleRepository.
- Produce immutable capability artifacts with content digests; keep repository blob indexes out of experience manifests.
- Reuse AnyApp's existing repository-backed catalog/materializer and FSM_COS composition path. Do not create a second repository catalog or loader in Visualize.
- Resolve ontology + exact approved version + digest to verified artifacts, then resolve platform-local numeric runtime handles at the existing FSM_COS/platform boundary. Keep repository indexes, Domain runtime IDs, and platform handles as distinct namespaces.
- Compose Renderer and Visualize dependency-first through FSM_COS and expose the result only after complete validation.
- Pass a real Renderer frame through the composed Visualize capability into the existing CPU/SVG backend.
- Fail closed for missing artifacts, unapproved/incompatible versions, digest mismatches, missing dependencies, duplicate ontology registrations, invalid local mappings, malformed envelopes, and failed loads.

**Exit evidence:** a repository-backed AnyApp integration fixture proves exact artifact retrieval and digest verification, FSM_COS runtime composition, expected dependency/load order, and CPU/SVG output. This is not GPU evidence.


## Milestone 1 — Candidate GPU proof

- **Partially evidenced:** the Vulkan adapter uploads known contiguous vertex/index/instance data through staging buffers and renders an indexed-instanced workload into an offscreen color/depth target. Mesa lavapipe pixel readback verifies transforms, per-instance tint, selected instance ranges, and order-independent near/far depth occlusion ([run #1728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832)). This is software-Vulkan correctness, not a physical-GPU or host-surface proof.
- Still prove a real GPU-backed surface for the selected native host; AnyApp/WPF host-window presentation is not implemented by this offscreen harness.
- **Verified on Mesa lavapipe:** `RenderIndexedWithComputeAsync` creates the compute descriptor/pipeline, dispatches against the same instance buffer later bound as vertex input, and records the compute-write → vertex-attribute-read dependency. `CreateGraphicsComputeAsync` selects the required graphics+compute family. The sample compiles `instance-tint.comp`, asserts the compute-written magenta pixel, and emits `COMPUTE_TO_RENDER_PIXEL_PROOF=64x64:COMPUTE_MAGENTA_INSTANCE:VERTEX_INPUT_CONSUMED:SAME_QUEUE` in [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521), Vulkan job `146315602676`, source `f847a43dceb0b47460eab38daa122d0567ab382f`. This closes the same-queue software-correctness gate only; it does not prove physical-GPU performance, asynchronous compute, or host presentation.
- Exercise resize, DPI, shutdown, resource disposal, and device failure behavior across the selected host lifecycle.
- Keep the browser/WebGPU path in the candidate design from the beginning; document capability differences rather than assuming parity.

**Exit evidence:** reproducible run instructions, a real hardware capture with device/driver details, array-upload and compute-to-render correctness, and diagnostics. The lavapipe offscreen proof is an intermediate software-correctness result, not completion of this milestone. Do not call a WPF DrawingVisual or placeholder rectangle a GPU backend.

## Milestone 2 — Data movement and frame scheduling

- Compare persistent GPU residency, incremental updates, mapped/upload buffers, storage buffers, textures, and hybrid layouts against actual update patterns.
- Define resource revisions, cache invalidation, disposal, and capability reporting.
- Replace any blocking per-frame synchronization with a measured, bounded resource/fence strategy.
- Make invalid/missing resource behavior explicit.
- Add diagnostics for device creation, shader/pipeline failures, uploads, and frame submission.

**Exit evidence:** backend-independent contract tests and a concrete backend passing them, plus measurements of allocations, copies, transfer volume, CPU submission, GPU timings, and frame-time distribution.

## Milestone 3 — Instancing and scaling

- Render a repeated population from compact instance arrays.
- Preserve stable entity identity across updates.
- Avoid one WPF visual or one CPU animation controller per entity.
- Add camera movement and deterministic per-instance variation.
- Benchmark multiple population counts, visible-detail levels, and resolutions.

**Exit evidence:** repeatable population measurements with frame-time percentiles, CPU/GPU timings, allocations, upload volume, memory, and hardware.

## Milestone 4 — Gesture pose path

- Define a minimal, documented Gesture-evaluated pose output.
- Use a CPU reference evaluator as a correctness baseline.
- Upload batched pose/instance data.
- Prototype GPU transition/pose evaluation where operations are parallel.
- Compare CPU and GPU output within declared tolerances.
- Keep FSM transitions, authoritative movement, and interaction validity outside presentation-only results.

**Exit evidence:** deterministic test vectors and a visible moving squad.

## Milestone 5 — Renderer integration

- The narrow Renderer RenderFrame / RenderDrawCommand → VisualizerFrame / VisualizerDrawCommand adapter exists and has a tri-view CPU proof: GUI.SVG documentation output, an inspectable Renderer JSON projection, and Visualize-owned SVG output from the same adapted frame. The Laboratories Vulkan harness now also exercises the real Renderer distance/event-horizon selector at two observer positions, preserves source provenance and entity/part identity through adaptation, and resolves the resulting frame into the software-Vulkan workload. This is a deterministic consumer proof, not yet the production observer → Event Horizon/bucket → selected-work → frame-assembly pipeline or live host camera/scene path.
- Preserve Event Horizon policy as Renderer-owned.
- Support a near/middle/far representation transition without identity discontinuity.
- Render a physical squad standard as a world object.
- Test occlusion and silhouette through dust/smoke.

**Exit evidence:** a visible scene using the real Renderer output path, not a separately hard-coded mock that bypasses the contract.

## Milestone 6 — Living battlefield slice

First visually meaningful raWWar scene:
- ground and horizon;
- camera movement;
- a moving squad of recognizable soldiers;
- the physical unit standard carried by the designated soldier;
- dust/smoke and lighting sufficient to test silhouette and occlusion;
- a vehicle or structure;
- near/far representation transitions;
- one real Gesture, such as marching or a vehicle interaction.

**Exit evidence:** reproducible build/run, screenshot or capture, workload definition, performance data, and a clear list of simulated versus visual-only details.

## Milestone 7 — Browser path and parity

- Render the same conceptual scene using a browser-compatible path, likely WebGPU.
- Keep Blazor/DOM types out of core scene and Gesture contracts.
- Report browser/device limits and define fallback support.
- Compare shared semantics and data layouts without claiming pixel-identical native/browser output unless verified.

The browser path constrains the shared data model from the beginning; this milestone measures how much functionality and performance can be shared in practice.

## Milestone 8 — Scale and advanced GPU work

Only after measuring the living battlefield slice:
- GPU-driven culling and indirect drawing;
- broader pose evaluation;
- particle systems for dust, smoke, sparks, debris, and weather;
- physics-grounded lighting and independently scheduled shadow work, with explicit light-source conventions and dependency-aware invalidation;
- lighting and shadow capability experiments across applicable Event Horizons, including a dark base, moving headlamps, and atmospheric occlusion;
- optional LUT/native-math/approximation benchmarks only when profiling identifies a relevant bottleneck;
- streaming and resource residency;
- asynchronous compute where measured beneficial;
- device-loss recovery;
- regression benchmarks for population, memory, and frame latency.

## Lighting and math: deliberately staged

See [Physics-based lighting, shadows, and extensible math](LIGHTING_AND_SHADOWS.md). First establish a small correct lighting path and its source conventions. Then separate the work descriptions, test invalidation, and introduce independent cadence. Only after a representative scene exists should we compare more expensive lighting techniques or alternative math implementations. No standalone math package or LUT dependency is required for the first visible scene.

## Release gates

- Tests and CI pass.
- Public APIs and package dependencies are reviewed.
- Supported backends and hosts are explicitly named.
- Performance claims include repeatable hardware/workload details.
- Visualize and Renderer capability artifacts are delivered through the MicroBundle/repository/FSM_COS path, not as NuGet capability packages. Ordinary NuGet implementation dependencies remain permissible. Artifact publication remains separately gated by explicit release approval.
