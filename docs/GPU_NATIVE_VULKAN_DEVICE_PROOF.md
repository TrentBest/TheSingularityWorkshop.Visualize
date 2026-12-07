# Native Vulkan GPU Proof — First Device-Backed Milestone

**Current implementation status (2026-12-07; this summary supersedes earlier dated checkpoints below):**

- The optional Vulkan adapter creates a logical device for an explicitly selected adapter, allocates/binds native buffers, and performs bounded staging upload/readback with fence-completed submissions.
- The offscreen graphics path creates color/depth attachments and executes one indexed-instanced draw from the Visualize-encoded 80-byte row-major instance stream.
- Mesa lavapipe pixel readback verifies the non-symmetric red transform, translated green instance, source-range compaction, and order-independent near-red-over-far-blue depth occlusion in [Vulkan proof run #1728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832), job `146003369827`.
- **Same-queue compute-to-render is now pixel-verified:** [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521), Vulkan job `146315602676`, ran on Mesa lavapipe at source `f847a43dceb0b47460eab38daa122d0567ab382f`. The compute shader wrote the first 80-byte instance record's tint to magenta; the graphics pass consumed that same buffer as vertex-instance input, and 64×64 readback emitted `COMPUTE_TO_RENDER_PIXEL_PROOF=64x64:COMPUTE_MAGENTA_INSTANCE:VERTEX_INPUT_CONSUMED:SAME_QUEUE`. The same run also passed clear, indexed-instancing, source-range, and depth-occlusion pixel assertions.
- The exact-head companion workflows also passed: Drone Construction #1812, Observer presentation #890, Capsule Clinic #660, and Pages artifact #210. Pages artifact assembly succeeded; its deploy job was skipped by the manual gate. Sith Policy #598 completed successfully, but the live branch inventory still contains four branches and is not compliant with the exact `development` + `master` policy.
- **Not proven:** physical-GPU execution/performance, AnyApp/WPF host-window presentation, and a live Renderer-driven scene. The Vulkan evidence is offscreen software-Vulkan correctness only.
- The public Visualize scene-to-pixel path and its companion integrations are CPU/SVG evidence; they do not establish that the Renderer-driven scene is using the Vulkan adapter.


- The optional Vulkan adapter creates a logical device for an explicitly selected adapter, allocates/binds native buffers, and performs bounded staging upload/readback with fence-completed submissions.
- The offscreen graphics path creates color/depth attachments, executes one indexed-instanced draw from the Visualize-encoded 80-byte row-major instance stream, and reads back pixels.
- Mesa lavapipe verifies the non-symmetric red transform, translated green instance, source-range compaction, and order-independent near-red-over-far-blue depth occlusion in [Vulkan proof run #1728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832), job `146003369827`.
- The public Visualize scene-to-pixel path (resource catalog → scene snapshot → frame resolver → workload encoder → Vulkan draw) passed the build/test workflow on source `64889a2e6fb214974a6fb01dbe656f865a0b9a58` in [run #1768](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47696093583).
- Queue selection has a deterministic capability selector. Default `CreateAsync` requires graphics; `CreateGraphicsComputeAsync` requires graphics+compute on one family and exposes the selected queue flags. The selector and device API are verified by [Build and test #1782](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47700535469).
- **Implemented in source; exact-head proof pending:** `RenderIndexedWithComputeAsync` creates a compute pipeline and storage-buffer descriptor set, dispatches against the existing instance buffer, and records a compute-shader-write → vertex-input-read dependency before the graphics draw. The sample shader rewrites the first instance tint to magenta and the readback assertion checks that the graphics stage consumed it. The current implementation head is `d408e8d7f7138b72826b76c7762abfcd56dddc79`; [Build and test #1808](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723065378) is queued. Do not classify compute-to-render as verified until the exact-head pixel assertion passes.
- **Not proven:** physical-GPU execution/performance, AnyApp/WPF host-window presentation, and a live Renderer-driven scene. The verified native graphics result is offscreen software-Vulkan correctness only.
- The latest verified Pages artifact is [Pages run #202](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47719908725) on source `0fcebf2141209fea900741f2748abd15fa1ac80b`; build and upload succeeded, deployment was skipped. Later documentation and compute implementation commits have their own exact-head validation pending.

**Status (2026-12-05):** the Vulkan adapter on `development` creates a logical device for an explicitly selected adapter, allocates and binds native buffers, and implements bounded staging-buffer upload/readback through a command pool, one-time command buffers, queue submission, and per-transfer fences. Host-visible memory is required for staging; host-coherent memory is preferred, with explicit flush/invalidate for non-coherent fallback. The caller-facing transfer methods are synchronous and serialized under the device lifetime lock. GitHub Actions run [47460214195](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47460214195), job `145483626244`, completed the native transfer harness on Mesa 25.2.8 `llvmpipe` (LLVM 20.1.2) using .NET SDK 10.0.404. The harness reported successful software-device creation, native allocation, fenced uploads/readbacks, repeated range replacement, bounds, cancellation, and disposal. After the Phase 2 image-resource increment, Actions run [47492246558](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47492246558), job `145587385821`, also passed on Mesa lavapipe: the selected device reported `R8G8B8A8Unorm`, created a 64×64 device-local offscreen color image and image view, and disposed the resource. The complete main build/test and companion proof jobs passed on source head `08281485cc41ba412c45662d37ddafd836a6c33e`. The next layout-transition increment then passed in [Actions run 47492665184](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47492665184), Vulkan job `145588714398`, on source `3df137b47971c2899aea4af69d0cc909c0003d2d`: lavapipe fence-completed `UNDEFINED → COLOR_ATTACHMENT_OPTIMAL → TRANSFER_SRC_OPTIMAL → COLOR_ATTACHMENT_OPTIMAL`, and the harness verified the tracked layout after every transition. The main build/test, Drone proof, GUI.SVG package proof, Observer presentation proof, Capsule Clinic proof, and Sith Policy also passed for that source head. This is software-Vulkan resource-creation and layout-transition evidence only. The subsequent clear/readback proof passed in [Actions run 47493420702](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47493420702), Vulkan job `145591060387`, on Mesa lavapipe: a 64×64 image was cleared to magenta, copied to host memory, and all 4,096 pixels matched the expected RGBA bytes. The temporary companion-workflow failure on that source was traced to the newly added provenance sidecar missing its namespace import; commit `fa887c4` corrected the import, and all workflows (main build/test including Vulkan, Drone, GUI.SVG, Observer, Capsule Clinic, and Sith Policy) then passed on `fa887c4a297c2c3ba0725c57f3d468833d9bf94f`. The clear-only result was superseded by the indexed-draw increment on 2026-12-05. Commit 94be6d4c7178afe1777f34c1a7fd97711fa62788 adds a real Visualize VisualizerWorkloadEncoder input, device-local vertex/index buffers, shader modules, render pass, graphics pipeline, CmdDrawIndexed, fenced submission, and image readback. The subsequent API correction is commit e9ac8def3963eff6f74a6338386c3d146808929b. Actions run 47495503996, job 145597587602, completed on Mesa llvmpipe (LLVM 20.1.2) and emitted GPU_CLEAR_PIXEL_PROOF=64x64:MAGENTA:ALL_PIXELS_MATCH and INDEXED_DRAW_PIXEL_PROOF=64x64:CENTER_RED:CORNER_BLACK. The harness checks the triangle center and background corner pixels against expected RGBA values. This is a single non-instanced, position-only indexed triangle on software Vulkan. It does not yet consume instance transforms or material color, use depth testing, prove physical-GPU execution/performance, or present through AnyApp. The log's EVIDENCE_CLASS=SOFTWARE_VULKAN_ONLY is authoritative; no host-presentation or physical-hardware performance proof exists.

This is the first implementation slice under [Visualize #54](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/54). It deliberately starts below the WPF surface boundary so native GPU execution can be proven without waiting for AnyApp's host integration.

## Ownership

- Visualize owns frame/resource semantics and the backend-neutral execution contract.
- Visualize.GPU owns device/resource lifetime, upload policy, command submission, synchronization, diagnostics, and backend adapters.
- The Vulkan adapter owns Vulkan handles, queues, memory selection, command pools/buffers, fences, and API-specific validation.
- AnyApp owns native host consent/policy and the eventual WPF surface bridge. It must not leak WPF/HWND/Vulkan handles into Visualize core.
- Renderer owns observer-relative representation, horizon cadence, and invalidation decisions.
- The OS and vendor driver remain responsible for hardware initialization and kernel-level execution.

## Milestone 1 — actual Vulkan device and buffer execution

1. Reuse `VulkanAdapterProvider` for physical-device inventory; do not duplicate discovery.
2. Add explicit device creation for a caller-selected enumerated adapter. Select queue families by required capabilities, not enumeration order.
3. Report device-created state separately from discovered state, including selected queue-family/capabilities and actionable initialization failures. **Implemented:** explicit adapter matching, graphics-family selection, logical-device creation, graphics queue retrieval, and a command pool for that family.
4. Implement `IGpuDevice` and `IGpuBuffer` in the optional Vulkan adapter. Validate descriptors and usage flags before allocation.
5. **Implemented first transfer path:** bounded contiguous upload through a host-visible staging allocation; host-coherent memory is preferred and non-coherent memory is flushed before submission. A one-time command buffer copies into the destination and publishes transfer writes to later device accesses. The transfer is fence-completed before staging cleanup. Device-local memory is never assumed to be host-mappable.
6. **Implemented first readback path:** `IGpuDevice.ReadbackAsync` returns a caller-owned byte-array snapshot for an explicit bounded range. `GpuBufferDescriptor.ValidateReadbackRange` requires `TransferSource`, checks overflow-safe bounds, and rejects lengths above `int.MaxValue`. Vulkan copies into host-visible staging memory, waits for its fence, invalidates non-coherent mapped memory, then copies into the managed result. The committed `samples/VulkanTransferProof` harness verifies repeated range replacement, bounded readbacks, byte-for-byte equality, cancellation, and disposal on Mesa lavapipe in CI. This is not exhaustive stress or native failure-injection coverage; those remain follow-up work.
7. Run on at least one named physical GPU and preserve device, driver, API, runtime, source SHA, and raw verification output. A software Vulkan device is correctness evidence only and must be labelled as such.

## Host-owned Vulkan context (MyVR / OpenXR follow-on)

The standalone owned-device path must remain independent of host integration. MyVR's OpenXR runtime creates the Vulkan instance, physical device, logical device, and graphics queue through its Vulkan enable2 initialization. Visualize must therefore add a separate borrowed-context mode for MyVR: accept trusted host-owned handles and queue identity, create only Visualize-owned child resources, and never destroy or replace host-owned instance/device/queue handles. Queue submission, synchronization, and image-layout transitions need an explicit contract. MyVR retains ownership of OpenXR frame pacing, swapchain acquire/wait/release, projection views, and `xrEndFrame`; Visualize must not advance or block that lifecycle. Offscreen pixel proof does not close this integration gate.

## Milestone 2 — GPU-owned pixels

1. **Implemented and verified on software Vulkan:** select a supported offscreen color format; allocate/bind a device-local 2D image and image view; track layouts and submit fenced transitions; clear the image; copy to host-visible memory; and verify every pixel. The 64×64 magenta clear proof passes on lavapipe. Format selection now requires all three optimal-tiling features needed by the actual usage flags: color attachment, transfer destination, and transfer source. The separate indexed-draw proof now verifies an actual graphics pipeline and rendered pixels on software Vulkan.
2. **Implemented and verified on software Vulkan:** encode one resolved Visualize draw with VisualizerWorkloadEncoder; upload its position-only vertex and uint32 index arrays into device-local buffers; create shader modules, render pass, framebuffer, and graphics pipeline; issue one CmdDrawIndexed; fence the submission; and read back the resulting image.
3. **Pixel assertions passed:** the 64×64 lavapipe harness verifies the selected instances, background, and depth occlusion of overlapping near/far geometry in both submission orders. It is not a Renderer-driven live scene.
4. Preserve raw RGBA/PNG plus device and workload metadata as a follow-on evidence improvement; the current CI log proves the center/corner byte assertions but should not be described as preserving a PNG artifact unless one is actually emitted.
5. **Implemented and verified on Mesa lavapipe (2026-12-07):** `RenderIndexedWithComputeAsync` dispatches a compute shader against the same 80-byte instance buffer later consumed as vertex input by the indexed-instanced graphics draw. The explicit compute-write → vertex-attribute-read buffer dependency is recorded in the same command buffer. The magenta-instance readback assertion passed in [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521), Vulkan job `146315602676`, source `f847a43dceb0b47460eab38daa122d0567ab382f`. This is same-queue software correctness, not asynchronous compute, physical-GPU performance, or host presentation.

Offscreen pixel correctness proves GPU rendering, not WPF presentation. Do not conflate these gates.

## Indexed-instancing implementation increment (2026-12-05)

Commit `712a2d632cc7b38cdb343a04fc94d8d6f4afabdb` changes the Vulkan graphics path to upload the existing Visualize 80-byte instance records as a second vertex stream with `VertexInputRate.Instance`. The pipeline maps four row-major matrix rows to vertex locations 1–4 and RGBA tint to location 5; location 0 remains position-only geometry. One `vkCmdDrawIndexed` now submits `workload.InstanceCount` instances. The array-first encoder already compacts the requested source range, so the native draw uses Vulkan `firstInstance=0` after encoding rather than applying the source offset twice.

The proof fixture now supplies three source records: a blue sentinel at index 0, a red instance at index 1 with a deliberately non-symmetric transform, and a green instance at index 2. Its draw command requests `FirstInstance=1`, `InstanceCount=2`; the encoded payload must contain exactly two 80-byte records. The shader consumes the matrix and tint. Pixel assertions target the red left instance, green right instance, and black background, and the log marker is `INDEXED_INSTANCED_DRAW_PIXEL_PROOF`.

**Validation status (verified 2026-12-06):** Actions run [47619631029](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47619631029), Vulkan job `145987543790`, passed on Mesa lavapipe. The log emitted `GPU_CLEAR_PIXEL_PROOF=64x64:MAGENTA:ALL_PIXELS_MATCH`, `INDEXED_INSTANCED_DRAW_PIXEL_PROOF=64x64:LEFT_RED:RIGHT_GREEN:CORNER_BLACK`, and `INSTANCE_RANGE_PROOF=FIRST_INSTANCE_1:COUNT_2:80_BYTE_ROW_MAJOR:ONE_DRAW`. The harness confirms the blue sentinel source instance was excluded, the non-symmetric red transform and green translated instance produced the expected separate pixels, and the background remained opaque black. All four jobs in run #1711 passed: main build/test, GUI.SVG package proof, Drone construction frame proof, and Vulkan software proof. This is pixel-verified indexed-instancing on software Vulkan only. No physical GPU, depth, compute-to-render, or AnyApp presentation claim is made.

## Milestone 3 — AnyApp host surface

AnyApp supplies an opt-in host-owned surface bridge for its existing WPF window. The host retains ownership of the dispatcher, window, DPI, visibility, resize, and shutdown. Visualize receives only a narrow surface/lifecycle contract; native handles stay inside the adapter boundary. Device loss, surface recreation, and clean shutdown must be tested before the path is called host-integrated.

The surface bridge is a graphics/presentation capability and permission decision distinct from AnyApp's general-purpose GPU-compute permission. A browser page must never obtain native GPU handles through this path.

## Array-first and Event-Horizon workload

Use the existing deterministic dataset generator and its hash-verified vertex/index/instance arrays. The eventual comparison must include:

- indexed and instanced draws at 1k, 10k, and 50k populations where hardware permits;
- near-cohort changes while far-cohort resources remain resident;
- Renderer decision traces, with trace-driven refreshes distinguished from live Renderer execution;
- resource revision changes and targeted invalidation;
- retained distant output reuse, with observer translation/rotation and disocclusion correctness treated explicitly.

The Vulkan adapter must not invent Renderer policy or turn each instance into an independent submission.

## Measurements and evidence labels

Record cold initialization, CPU preparation, bytes encoded, bytes submitted, physical transfer only where observable, resource creations/reuse, command submission, GPU timestamps when supported, readback, frame intervals, allocations, memory, and p50/p95/p99. Include adapter/device/driver/API, OS, build configuration, resolution, present mode where applicable, source SHA, workload seed, and dataset hashes.

Use these evidence labels consistently:

- **discovered** — API enumerated an adapter;
- **device-created** — a logical device was created for the explicitly selected adapter and its selected graphics queue was retrieved;
- **GPU-executed** — transfer commands actually ran on the selected device and completed through a fence; graphics-workload execution remains a separate proof;
- **pixel-verified** — GPU-produced image readback matched deterministic expectations;
- **host-presented** — pixels were presented through the actual AnyApp surface;
- **hardware-benchmarked** — repeatable measurements exist on named physical hardware.

Build success, fake providers, and software adapters must never be promoted to physical-hardware evidence.

## Guardrails

- Keep the implementation opt-in and isolated in `TheSingularityWorkshop.Visualize.GPU.Vulkan`.
- Keep Vulkan/Silk.NET types out of Visualize core, Renderer, FSM_API, and AnyApp's portable contracts.
- Do not add a mandatory CUDA dependency or choose a vendor-specific path by vendor name.
- Keep CPU/SVG as deterministic reference/fallback.
- No NuGet publication, release, merge, deployment, master edits, or branch deletion is part of this milestone.


## Phase 2 implementation sequence — offscreen indexed pixels

The first graphics proof should be deliberately smaller than the full Renderer workload, but it must use the repository's real array contract rather than a hand-authored GPU-only vertex format.

### Boundary and input

- Keep graphics execution inside the optional Vulkan adapter. Do not add Vulkan/Silk.NET references to Visualize core or the API-neutral `IGpuDevice` / `IGpuBuffer` contracts merely to get the first pixels.
- Consume a resolved Visualize draw (or its existing `VisualizerFrameResourcePlan`) and encode it with `VisualizerWorkloadEncoder`. The current v1 layout is position-only XYZ float32 vertices (12-byte stride), uint32 indices, and 80-byte instance records (row-major 4x4 float32 matrix followed by RGBA float32).
- The deterministic baseline is the existing ArrayFirstWorkload triangle: three vertices and indices `0, 1, 2`. Its dataset generator and manifest remain the source of truth for byte order, layout, seed, and hashes.
- The first pixel proof may render one non-instanced triangle to isolate pipeline correctness. The indexed-instancing implementation is now present; keep its software-Vulkan pixel assertions as the verification gate and do not silently substitute per-instance draw calls.

### Native execution stages — original checklist (historical; superseded by the current implementation status and depth-tested proof below)

1. **Implemented and software-device verified:** `VulkanOffscreenColorFormatSelector` deterministically prefers `R8G8B8A8_UNORM`, falls back to `B8G8R8A8_UNORM`, and rejects formats missing optimal-tiling color-attachment, transfer-destination, or transfer-source support. Unit tests cover preference, fallback, and unsupported-feature rejection. `VulkanGpuDevice.SelectOffscreenColorFormat()` queries the selected physical device. `CreateOffscreenColorImageAsync` creates a device-local 2D color image, binds dedicated memory, and creates its color image view. Lavapipe CI created/disposed a 64×64 image successfully. Select a depth format only when the baseline pipeline actually enables depth testing; do not allocate unused depth resources.
2. **Implemented and software-device verified:** track the last fence-completed image layout and submit explicit barriers for color-attachment and transfer-destination/source transitions. The harness asserts each tracked layout after fence completion. A transfer clear and image-to-buffer readback verify all expected pixels. The indexed-draw render pass and pixel readback are now implemented and verified on software Vulkan.
3. **Implemented:** create a graphics render pass and pipeline with explicit viewport/scissor, rasterization, multisample, blend, vertex-input, and attachment state. CI compiles the checked-in GLSL shader sources to SPIR-V before running the proof.
4. **Implemented:** upload the Visualize-encoded vertex and index arrays through the proven staging path, bind both buffers, and issue `CmdDrawIndexed` for the baseline triangle.
5. **Implemented:** fence the graphics submission, transition the color image to transfer-source optimal, and copy the image into host-visible memory for readback.
6. **Implemented for the current offscreen image path:** account for `VkSubresourceLayout` row pitch and image offset when reading mapped memory.
7. **Verified on lavapipe:** assert that the 64×64 image center is red and a background corner is opaque black. CI logs the software adapter and exact pixel-proof markers. PNG and a complete machine-readable evidence manifest remain follow-up work.
8. **Next:** add the array-first instanced draw as a separate assertion. Validate matrix convention with a non-symmetric transform so a transposition bug cannot pass accidentally.

### Failure and lifecycle coverage

- Exercise unsupported color-format selection with a diagnostic instead of proceeding with an invalid image.
- Exercise command recording/submission failure cleanup so image, view, framebuffer, memory, shader modules, pipeline, and temporary buffers are destroyed in dependency-safe order.
- Keep queue submission serialized under the current device lock for the first proof. Do not add staging rings, timeline semaphores, multiple queues, or asynchronous presentation before correctness is established.
- Check cancellation before submission; after submission, wait for safe completion before reclaiming any resource, matching the transfer contract.

### Evidence gate

The first passing lavapipe run earns **pixel-verified (software Vulkan)** only. It does not earn physical-GPU, host-presented, or benchmarked status. The proof must fail if the expected pixels are absent, and the uploaded/readback data and image manifest must be retained as CI artifacts. A later named physical GPU/driver run is a separate evidence record.


## Indexed-instancing verification (2026-12-06)

The indexed-instancing fixture was first pixel-verified by run [47619631029](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47619631029), job `145987543790`. That earlier checkpoint used two instances. The current fixture selects three 80-byte records (`FIRST_INSTANCE_1:COUNT_3`): red near geometry, green translated geometry, and a blue far occluder. The workflow selected Mesa lavapipe; this remains software-Vulkan correctness evidence. The subsequent depth-tested milestone is recorded below.


## Depth-tested rendering — format-selection groundwork (intermediate checkpoint, 2026-12-06)

The selector increment added `VulkanOffscreenDepthFormatSelector` and focused unit tests. The selector deterministically prefers `D32_SFLOAT`, falls back to `D16_UNORM`, and rejects candidates without the optimal-tiling `DEPTH_STENCIL_ATTACHMENT` feature. At that intermediate checkpoint this was only capability-policy groundwork. The selector tests passed in [Actions run #1721](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624272468). The full resource, render-pass, pipeline, and pixel-proof implementation is recorded in the next section and supersedes the earlier limitation.

This gate was closed by the subsequent implementation and lavapipe pixel proof below: overlapping geometry now verifies that the nearer surface wins regardless of submission order.

## Depth-tested rendering — implemented and pixel-verified (2026-12-06)

The Vulkan offscreen image now owns both color and depth resources. The depth selector prefers D32_SFLOAT and falls back to D16_UNORM; unsupported formats fail closed. The device creates a device-local depth image, binds dedicated memory, and creates a depth-only image view. Disposal destroys the depth view before its image and allocation.

`RenderIndexedAsync` now creates a two-attachment color/depth render pass and framebuffer. The depth attachment is cleared to 1.0 for each render; the graphics pipeline enables depth testing and writes with `CompareOp.Less`. Vulkan/Silk.NET types remain isolated in the optional adapter.

**Validation:** [Actions run #1727](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624563651) passed all four jobs after the depth resource and pipeline changes. The stronger overlapping-geometry fixture then passed in [Actions run #1728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832), Vulkan job `146003369827`, on Mesa lavapipe. Near red and far blue triangles occupy the same screen location; the nearer red surface wins in both submission orders. The harness emits `DEPTH_TEST_PIXEL_PROOF=64x64:NEAR_RED_OCCLUDES_FAR_BLUE:ORDER_INDEPENDENT`. Build/test, Vulkan proof, GUI.SVG package proof, and Drone proof all passed. This is **pixel-verified software Vulkan** only—not physical-GPU, hardware-benchmark, compute-to-render, Renderer-driven live-scene, or AnyApp host-presentation evidence.

The next native milestones remain compute-to-render, then the separate AnyApp host-owned Vulkan/OpenXR surface bridge. MyVR retains ownership of OpenXR frame pacing, swapchain lifecycle, projection views, and `xrEndFrame`.

## Public scene-to-pixel contract path (implemented and CI verified — 2026-12-07)

The Vulkan indexed-instancing sample now creates its workload through the public Visualize scene path rather than constructing `ResolvedVisualizerDrawCommand` directly:

1. Register geometry, material, and instance snapshots in `VisualizerResourceCatalog`.
2. Create a `VisualizerDrawCommand` carrying a stable `VisualizerEntityId`.
3. Place that command in a `VisualizerSceneObject` and complete `VisualizerSceneSnapshot`.
4. Create a fixed-observer `VisualizerFrame` through `CreateFrame`.
5. Resolve the frame through `VisualizerFrameResolver.Resolve`, which validates the resource identities and ranges.
6. Encode the resolved command with `VisualizerWorkloadEncoder` and submit those exact bytes to `VulkanGpuDevice.RenderIndexedAsync`.

The sample emits `VISUALIZER_SCENE_CONTRACT_PROOF` with scene identity, revision, semantic entity ID, and resolved-draw count. The existing pixel assertions remain in place: left red, right green, opaque black background, and depth-order-independent near-surface occlusion. This proves the public Visualize scene/frame/resource boundary reaches the existing software-Vulkan renderer; it does not yet prove a Laboratories-owned semantic fixture, live Renderer selection, physical GPU, or host presentation.

The complete four-job Visualize workflow passed in [Actions run #47700376819](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47700376819), including the native software-Vulkan transfer/pixel proof and this public scene-to-pixel path. This confirms the public contract reaches the software Vulkan renderer, but the semantic entity is still generic.

The Laboratories source fixture is available at [ScientificSceneSpecimen/specimen.json](https://github.com/TrentBest/TheSingularityWorkshop.SingularityLaboratories/blob/development/samples/ScientificSceneSpecimen/specimen.json), with its [provenance and evidence boundary](https://github.com/TrentBest/TheSingularityWorkshop.SingularityLaboratories/blob/development/samples/ScientificSceneSpecimen/README.md). The Vulkan proof now checks out that manifest from Laboratories in CI, validates its educational evidence classification and expected model outputs, selects stable semantic IDs for the resistive load, lumped thermal body, and electrical meter, derives stable Visualizer entity identities from those IDs, resolves three scene objects through the public scene/frame/resource path, combines their encoded geometry/index/instance arrays, and submits the combined workload to the same indexed Vulkan renderer. The depth-order reversal keeps each semantic identity attached to its corresponding instance while changing submission order.

The complete four-job Visualize workflow passed in [Visualize build/test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226). The Laboratories-backed Vulkan job `146328220089` confirms the checked-out fixture identity, all three semantic entity IDs, three resolved scene objects, the 64×64 indexed-instanced pixel proof, compute-to-render pixel proof, order-independent depth pixel proof, and `EVIDENCE_CLASS=SOFTWARE_VULKAN_ONLY`. The Drone construction-frame proof, GUI.SVG package proof, and main build/test job also passed. This is a verified software-Vulkan integration, not physical-GPU or host-presentation evidence. Cross-repository acceptance remains tracked in [Singularity Laboratories #10](https://github.com/TrentBest/TheSingularityWorkshop.SingularityLaboratories/issues/10) and [Visualize #56](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/56). The Laboratories .NET specimen test passed in [run #514](https://github.com/TrentBest/TheSingularityWorkshop.SingularityLaboratories/actions/runs/47726874698).
