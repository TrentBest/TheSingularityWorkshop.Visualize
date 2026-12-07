# StoryBuilder Handoff — Visualize

**Status:** Exact-head Build and test #1812, Pages artifact #210, Observer presentation #890, Capsule Clinic #660, and Sith Policy #598 workflows passed on `development` revision `f847a43dceb0b47460eab38daa122d0567ab382f`; Pages artifact assembly succeeded and deployment was skipped by its explicit manual gate. Same-queue compute-to-render is now pixel-verified on Mesa lavapipe. The branch inventory remains non-compliant (four branches), and Sith success on `development` is warning semantics, not proof of exact two-branch compliance.  
**Evidence baseline:** Vulkan depth run [#1728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832) passed on Mesa lavapipe and emitted `INDEXED_INSTANCED_DRAW_PIXEL_PROOF=64x64:LEFT_RED:RIGHT_GREEN:CORNER_BLACK`, `INSTANCE_RANGE_PROOF=FIRST_INSTANCE_1:COUNT_3:80_BYTE_ROW_MAJOR:ONE_DRAW`, and `DEPTH_TEST_PIXEL_PROOF=64x64:NEAR_RED_OCCLUDES_FAR_BLUE:ORDER_INDEPENDENT`. The new same-queue compute-to-render proof passed in [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521), Vulkan job `146315602676`, source `f847a43dceb0b47460eab38daa122d0567ab382f`, emitting `COMPUTE_TO_RENDER_PIXEL_PROOF=64x64:COMPUTE_MAGENTA_INSTANCE:VERTEX_INPUT_CONSUMED:SAME_QUEUE`. These are software-Vulkan correctness results, not physical-GPU performance or host presentation.

## Visitor identity

Visualize is the **Visualization Laboratory**: the place to inspect what presentation execution actually does, compare distinct execution paths, and see the evidence boundary between a browser experiment, a .NET-generated artifact, and device-backed rendering.

It should not be introduced as a finished general-purpose GPU renderer. The lab's job is to make the work observable and let visitors experiment without confusing a demonstration with production capability.

## StoryBuilder shared-contract alignment

Visualize adopts StoryBuilder's [Cinematic Pages Experience Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/CINEMATIC_PAGES_EXPERIENCE_CONTRACT.md) and [Repository Cinematic and Navigation Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/REPOSITORY_CINEMATIC_AND_NAVIGATION_CONTRACT.md). Its primary interaction mode is **domain-specific instrument / direct manipulation**, not FPS or point-and-click movement. The five beats explain the laboratory, its ownership boundary, the distinct CPU/SVG, browser WebGPU, and native Vulkan paths, bounded proof, and the handoff into Primitive Lab.

The current opening is silent by design, caption-complete, user-paced, skippable with Escape, replayable, keyboard-operable, and reduced-motion aware. The Primitive Lab remains a browser JavaScript/SVG teaching experiment, not the C# backend. Starbase 01 is a browser WebGPU camera-path previsualization, not a simulated planet, walkable hangar, raWWar avatar handoff, or Renderer-driven frame. No audio playback integration is claimed; touch acceptance and a persistent return-to-StoryBuilder-atlas control remain follow-up visitor-experience work. StoryBuilder owns the destination register and eventual shared declaration schema; Visualize does not create a competing local schema.

## Arrival sequence now on development

The landing page now opens with **Make the invisible work visible**: a five-beat guided arrival that frames Visualize as the Workshop's Visualization Laboratory.

1. Arrival — Visualize turns selected presentation work into an inspectable frame.
2. Purpose — geometry, materials, instances, and draw commands become host-presentable output.
3. Composition — Renderer selects the observer-relative workload; Visualize executes it through distinct CPU/SVG, browser WebGPU, and native Vulkan paths.
4. Proof — the software-Vulkan depth, instancing, and same-queue compute-to-render evidence is linked directly, with physical-GPU, asynchronous-compute, AnyApp, and live-Renderer limits stated.
5. Handoff — visitors enter the interactive Primitive Lab.

The sequence is a modal dialog with keyboard focus kept inside while it is active. It is silent, caption-led, keyboard-skippable with Escape, manually advanceable, replayable, and respects reduced-motion preferences. It does not autoplay audio or claim that the browser lab invokes the C# backend. The Pages workflow now syntax-checks the cinematic JavaScript and runs a Node test for all five beats, the evidence-link beat, focus wrapping, skip, replay, reduced motion, Escape, and the Primitive Lab handoff. The existing lab cards—including Starbase 01—remain in the landing experience. Source assets are `docs/experience/visualize-cinematic.css` and `docs/experience/visualize-cinematic.js`.

## First interaction that works today

The current landing experience embeds **Primitive Lab — your first execution** from `samples/PrimitiveGallery/index.html`.

A visitor first receives a five-beat, silent arrival sequence, then enters Primitive Lab and can change primitive type, count, spread, size, and colour. The lab shows the generated SVG scene and its reported mark/element count and browser-side build time. The arrival can be skipped, replayed, or exited with Escape; reduced-motion preferences suppress transitions and animation.

Evidence boundary:
- This interaction is browser JavaScript + SVG. It does not call the C# Visualize assembly or its backend.
- Its build-time counter is local JavaScript generation/DOM insertion timing, not GPU timing or a benchmark.
- The separately checked-in SVG gallery outputs are generated through the C# Visualizer path; those artifacts are not the same execution path as the interactive browser lab.
- The page also links to separate WebGPU runners (Array-first and Soldier Field) and a browser lighting experiment. Those should retain their own evidence labels and browser/hardware prerequisites.

## Starbase 01: planetary approach previsualization

The Starbase 01 card now opens a standalone WebGPU exterior survey with a deterministic 180-point starfield, planetary backdrop, authored orbital-station mesh, and a 14-second orbit-to-hangar camera path. The path begins with the planet dominating the view and closes toward the hangar-facing side of the station. Visitors can interrupt it with pointer or wheel input; reduced-motion preference selects the final camera pose immediately. The geometry and camera path have separate Node contract tests, and both modules are required by Pages artifact validation.

This is a **camera-path previsualization**, not the completed raWWar opening. It does not yet implement a player avatar/spawn, blink occlusion, a first-person observer handoff, a walkable 3D hangar, shuttle interaction, Physics authority, or a live Renderer-to-WebGPU frame. The starfield and planetary sphere are authored visual geometry, not simulated celestial bodies. The raWWar-owned design and acceptance contract remains [Starbase 01 Cinematic Opening](https://github.com/TrentBest/raWWar/blob/development/docs/STARBASE_CINEMATIC_OPENING.md), supported by the [3D implementation plan](https://github.com/TrentBest/raWWar/blob/development/docs/STARBASE_3D_IMPLEMENTATION_PLAN.md). Visualize owns this bounded rendering/previsualization sample; raWWar owns the world and experience progression.

- [Starbase 01 WebGPU sample](../samples/Starbase01/WebGpuRunner/)
- [Starbase 01 implementation notes and test commands](../samples/Starbase01/WebGpuRunner/README.md)
- [Planet and camera geometry source](../samples/Starbase01/WebGpuRunner/starbase-geometry.mjs)
- [Deterministic camera path source](../samples/Starbase01/WebGpuRunner/starbase-arrival-camera.mjs)

## Current Pages artifact and deployment readiness

The Pages workflow copies `index.html`, `docs/`, `samples/`, and optional `assets/` into `_site`; validates required destinations including both Starbase 01 JavaScript modules; stamps the Jazz Hands identity on every published HTML page; and uploads the Pages artifact.

The Starbase 01 starfield and establishing camera pitch are included in the later `development` Pages artifact at `f847a43dceb0b47460eab38daa122d0567ab382f`. Exact-head checks passed:
- [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521) — success; includes the Vulkan software proof, Drone Construction proof, GUI.SVG package proof, and Visualizer test suite.
- [Pages artifact #210](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270779) — cinematic behavior tests, Jazz Hands stamping, and artifact upload succeeded; deploy job skipped.
- [Observer presentation #890](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270484) — success.
- [Capsule Clinic #660](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270685) — success.
- [Sith Policy #598](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270531) — workflow success, with the known non-default-branch warning semantics.

The Pages artifact contains the current Starbase geometry/camera source and cinematic tests. These checks verify source tests and artifact assembly, not a live published visitor session. Therefore:
- **Source implementation:** present at `f847a43dceb0b47460eab38daa122d0567ab382f`.
- **Exact-revision build/tests and companion proofs:** verified by the runs above.
- **Pages artifact assembly:** verified; deployment job skipped.
- **Published deployment / public route / live visitor behavior:** not verified and not claimed.

## Next showpiece: Event-Horizon City Survey

The next domain-neutral demonstration should be a **city-scale observer survey**, not another isolated primitive gallery and not a raWWar soldier scene. It should use one stable city/block identity while the observer moves through three scales: orbital overview, district/block, and close structural detail. Renderer must own near/middle/far representation selection and horizon invalidation; Visualize must consume the selected arrays and execute the presentation.

The test should deliberately combine:
- a recognizably composed 3D city block with roads, varied building silhouettes, a landmark, and an atmospheric dusk lighting treatment;
- repeated building/window/roadside instances from compact arrays, with stable IDs across observer movement;
- near-field edits while distant cohorts retain cached representations, followed by a targeted invalidation that visibly changes only the affected horizon;
- depth-tested occlusion and the already verified same-queue compute-to-render mutation in the native Vulkan proof path;
- a CPU/SVG reference output and a separate browser/native path only where each actually consumes the shared scene data;
- a visible diagnostics overlay showing selected horizon, entity counts, changed/reused cohorts, uploaded bytes, and evidence class.

The first pass should be a deterministic Renderer-driven CPU/SVG artifact with a compelling camera composition and explicit provenance; the second should feed the same encoded geometry/instance workload to the Vulkan adapter. Do not present the existing illustrative Drone Construction overlay as authoritative simulation state, and do not claim that a Renderer-driven live scene already reaches Vulkan. A final raWWar scene, including soldiers, remains owned by raWWar as the consuming Experience.

The live branch inventory still contains `development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`. Preserve the architecture branch while draft PR #48 remains open. The cinematic branch is the head of open draft PR #55; although its five implementation paths are already represented on `development`, PR #55 remains an open review record and its head branch must be preserved unless the user explicitly closes or otherwise resolves that PR. The repository therefore remains non-compliant with the exact two-branch Sith policy; no branch was deleted.

The workflow's deploy job is intentionally gated to a manual dispatch on `development` with `deploy=true`. Do not deploy or change that approval boundary as part of this handoff.

## Vulkan proof: present it as a bounded lab instrument

The Vulkan panel should be an evidence instrument, not the landing-page hero and not a production-renderer claim. Its current verified observation is:
- Mesa llvmpipe software Vulkan selected explicitly;
- a 64×64 offscreen target;
- one indexed-instanced draw consuming three selected 80-byte instance records, including overlapping near/far geometry;
- a source-range sentinel excluded by `FirstInstance=1` compaction;
- a non-symmetric red transform and a green translated instance;
- deterministic readback assertions: left red, right green, background opaque black.

Run [#1728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832), Vulkan job `146003369827`, passed and emitted `DEPTH_TEST_PIXEL_PROOF=64x64:NEAR_RED_OCCLUDES_FAR_BLUE:ORDER_INDEPENDENT` alongside the indexed-instancing pixel assertions. This is verified software-Vulkan graphics execution and pixel readback, not physical-GPU execution/performance, compute-to-render, AnyApp presentation, or a live Renderer-driven scene.

Suggested visitor-facing framing: **“Three selected instance records made it through one indexed Vulkan draw; near/far depth occlusion came back as verified pixels.”** Show the selected adapter name and evidence class beside the pixel result; make unproven gates visibly pending rather than implied.

## Ownership and next engineering boundary

- Renderer owns semantic identity, observer-relative representation, Event Horizon validity/invalidation, refresh decisions, and the resolved draw workload.
- Visualize owns adapter mapping, backend execution, native device resources, and readback.
- AnyApp owns its WPF host surface and host lifecycle; MyVR owns OpenXR device/frame/swapchain lifecycle.
- The Vulkan indexed-instancing and depth-tested increments are pixel-verified on Mesa lavapipe inside Visualize. The proof uses the existing 80-byte row-major records, one indexed-instanced draw, a non-symmetric transform, per-instance tint, and non-zero source `FirstInstance`; overlapping near/far geometry is tested in both submission orders. No Renderer API change is currently indicated. Compute-to-render is the next distinct native-rendering milestone.
- No Renderer API change is currently indicated.

## Compute-to-render implementation checkpoint

The graphics and depth path remains pixel-verified on Mesa lavapipe. The first same-queue compute-to-render implementation is now present in source, but its exact-head proof is pending:

- `GpuBufferUsage.ShaderRead` and `ShaderWrite` map to Vulkan storage-buffer creation usage.
- `RenderIndexedWithComputeAsync()` creates a compute shader module, descriptor-set layout/pool/set, and compute pipeline.
- The existing 80-byte instance buffer is allocated with both storage-buffer and vertex-buffer usage. The compute shader writes the first instance tint in-place; the same buffer is then bound as the graphics instance-rate stream.
- The command buffer records `CmdDispatch`, followed by an explicit `COMPUTE_SHADER / SHADER_WRITE` → `VERTEX_INPUT / VERTEX_ATTRIBUTE_READ` buffer dependency, then the indexed graphics draw.
- `CreateGraphicsComputeAsync()` and `VulkanQueueFamilySelector` require a single queue family with both graphics and compute capabilities. The sample now uses this path and fails closed if compute is unavailable.
- `samples/VulkanTransferProof/Shaders/instance-tint.comp` writes magenta to the first instance. The sample asserts that the left pixel becomes magenta while the right green instance and opaque-black background remain unchanged.
- The Build workflow compiles the compute shader to SPIR-V before running the Mesa lavapipe harness.

The current implementation head is `d408e8d7f7138b72826b76c7762abfcd56dddc79`; [Build and test #1808](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723065378) is queued. Compilation, dispatch, synchronization, and the pixel assertion are **not yet verified**. Until that run passes, keep compute-to-render classified as implemented/pending evidence, not complete.

Next: inspect the exact-head workflow result, fix any compile/runtime/synchronization failures, and retain the marker only when the pixel assertion proves the graphics stage consumed the compute-written value. The first proof remains same-queue; any later separate-queue design must model ownership transfer and inter-queue synchronization explicitly. No physical-GPU, AnyApp host-presentation, or live Renderer-driven native-scene claim follows from this offscreen proof.

## Links for StoryBuilder

- [Visualize Pages source](../index.html)
- [Primitive Lab source](../samples/PrimitiveGallery/index.html)
- [Primitive Lab evidence and limits](../samples/PrimitiveGallery/README.md)
- [Vulkan proof record](GPU_NATIVE_VULKAN_DEVICE_PROOF.md)
- [Vulkan implementation issue #54](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/54)
- [Cinematic arrival styling](experience/visualize-cinematic.css)
- [Cinematic arrival behavior](experience/visualize-cinematic.js)
- [Pages workflow](../.github/workflows/pages.yml)
- [Starbase 01 WebGPU survey](../samples/Starbase01/WebGpuRunner/)
- [Starbase 01 implementation notes](../samples/Starbase01/WebGpuRunner/README.md)
- [raWWar Starbase cinematic contract](https://github.com/TrentBest/raWWar/blob/development/docs/STARBASE_CINEMATIC_OPENING.md)

This handoff records current implementation and evidence only. It does not authorize or perform a Pages deployment, release, package publication, merge, master edit, or branch deletion.
