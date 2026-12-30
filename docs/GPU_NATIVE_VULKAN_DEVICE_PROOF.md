# Native Vulkan GPU Proof — First Device-Backed Milestone

**Current implementation status (2026-12-20; exact-head evidence):**

- **Academy producer-backed scene-to-pixel proof is verified on Mesa lavapipe.** Visualize source `596341132e360b413ba2c65708425fdb40bdbb71` passed [Build and test run 50689585200](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50689585200), Vulkan job `156413491875`. The proof checks out pinned Experiences source `2a579d557899e2dd1d42c3de6f9854effaf727cb` and executes the producer-owned `AcademyPresentationSnapshot → AcademyRenderFrameFactory` output through the existing Renderer adapter, Visualize resource planner/encoder, and `VulkanGpuDevice.RenderFrameAsync`.
- The exact-head proof validated source and observer provenance, 11 ordered draw ranges, stable entity/part identity, five distinct rune material colors in a 256×256 pixel readback, and SHA-256 `1905ba0b6ef2c803be7750645e6e37f8b4f11c670e31faa5117baa7c676e8efd`. The workflow validated the machine-readable manifest and uploaded the `academy-vulkan-pixel-proof` artifact (ID `17390859928`).
- The same Vulkan job also passed the existing native transfer, indexed-instancing, frame multi-draw, non-identity view-transform, compute-to-render, and depth-occlusion pixel proofs. Its explicit evidence marker is `EVIDENCE_CLASS=SOFTWARE_VULKAN_ONLY`.
- Exact-head Build/Test, Capsule Clinic, Observer-driven Renderer presentation proof, and Pages deployment also passed. The Sith Policy workflow failed because the repository currently has four branches: `architecture/visualize-microbundle-delivery`, `development`, `experience/visualize-cinematic-arrival`, and `master`. The two extra branches are identified for owner review; they were not deleted or modified.
- This closes the Academy producer-backed software-Vulkan scene-to-pixel proof, not live Renderer Event Horizon scheduling, a physical-GPU run, hardware benchmarking, AnyApp host presentation, browser WebGPU execution, or MyVR/OpenXR borrowed-device integration.

Historical milestone notes below describe earlier checkpoints and are retained for engineering provenance. They are superseded wherever they conflict with this exact-head summary.

**Current implementation status (2026-12-20; authoritative summary):**

- The optional Vulkan adapter creates a logical device for an explicitly selected adapter, allocates/binds native buffers, and performs bounded staging upload/readback with fence-completed submissions.
- The offscreen graphics path executes indexed-instanced draws from Visualize-encoded 80-byte row-major instance records. Mesa lavapipe pixel readback verifies transforms, selected source ranges, background pixels, and order-independent near/far depth occlusion.
- **Baseline frame-level multi-draw pixel proof is verified on Mesa lavapipe:** the earlier [Build and test run 50686400650](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50686400650), Vulkan job `156403354662`, passed at source `3447b51e8d2d49a4d344705369bf70b0a00a7e71`. It asserts two ordered draws sharing one packed geometry resource, distinct red/green pixels, and opaque-black background. The current implementation additionally preserves `VisualizerView` through planning/encoding and supplies view/projection through 128-byte vertex-stage push constants. The expanded non-identity observer-transform pixel proof is pending the exact-head CI run; do not treat the earlier identity-view baseline as proof of the new camera path.
- **Same-queue compute-to-render is pixel-verified:** [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521), Vulkan job 146315602676, verifies that a compute shader writes an instance tint and the following graphics draw consumes that same buffer, producing the expected magenta pixel.
- **Laboratories-backed semantic scene-to-pixel integration is verified:** [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226), Vulkan job 146328220089, loads the shared versioned educational specimen, preserves the resistive-load, lumped-thermal-body, and electrical-meter semantic identities through Visualize's public scene/frame/resource/workload contracts, and verifies indexed-instanced, compute-to-render, and depth-order pixels. All four jobs in that workflow passed.
- The Laboratories specimen is illustrative educational-model data, not physical telemetry or calibrated-instrument evidence. Visualize validates the declared fixture and maps its semantic identities; it does not duplicate the Physics model or claim to validate its equations.
- The current specimen consumer validates fixture/facility/experiment/model/instrument/channel identities and provenance, then writes `manifest.json`, raw RGBA readbacks, and normalized PNGs for indexed-instancing, compute-to-render, and reversed-depth output. The `development` workflow validates the manifest mappings and file hashes, then uploads `laboratory-scene-pixel-proof`. **Artifact retention is verified:** [Build and test #1864](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47932446102), Vulkan job `147024149514`, passed the specimen execution, manifest validator, and upload steps. Artifact ID `16109343522` was downloaded and inspected; it contains the manifest, three raw readbacks, and three PNG images, with manifest SHA-256 values matching the retained files. The manifest labels the run `SOFTWARE_VULKAN_ONLY` and preserves the three Laboratories semantic identities.
- The new Academy source-linked proof consumes the Experience-owned `AcademyRenderFrameFactory` output through the real Renderer adapter, Visualize resource planner/encoder, and Vulkan `RenderFrameAsync`. It is wired to pinned Experiences source `2a579d557899e2dd1d42c3de6f9854effaf727cb`; exact-head pixel validation is pending. It is not a live Renderer Event Horizon scheduling/selection loop or host-presented scene.
- **Not proven:** physical-GPU execution/performance, AnyApp/WPF host-window presentation, a live Renderer Event Horizon-driven Vulkan scene, browser WebGPU host execution, and MyVR/OpenXR borrowed-device integration. All Vulkan pixel evidence described here is Mesa lavapipe software-Vulkan correctness evidence, not physical-hardware benchmarking.

Historical milestone notes below describe earlier checkpoints and are retained for engineering provenance. They are superseded wherever they conflict with this current-status summary.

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
4. **Implemented in the specimen harness; artifact retention awaits the next workflow run:** write raw RGBA and normalized PNG readbacks for indexed-instancing, compute-to-render, and reversed-depth output, plus a SHA-256 JSON manifest containing fixture provenance, adapter classification, semantic-to-scene-object-to-resolved-draw mappings, stable entity IDs, geometry/material/instance resource IDs, source `firstInstance` ranges, compacted workload instance indices, workload hash, and image hashes. The `development` workflow uploads `artifacts/laboratory-scene/` as `laboratory-scene-pixel-proof` and fails if the directory is empty. Run #1820 completed before that upload step appeared in the workflow and therefore does not prove artifact retention.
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


## Exact-head validation checkpoint — 2026-12-07

Development source `d6c2c84f323e04675077e1edf73d420dd2d5280f` passed exact-head [Build and test run 47763296527](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47763296527): `build-and-test`, `drone-construction-frame-proof`, `vulkan-software-transfer-proof`, and `gui-svg-package-proof` all completed successfully. The Vulkan job executed the native upload/readback, compute-to-render, and indexed-draw proof, then completed `Upload Laboratories scene provenance and pixel evidence`. The workflow listed the `laboratory-scene-pixel-proof` artifact (ID `16035323306`, 3,501 bytes; expires 2027-03-07). This confirms upload/retention metadata for this exact head; the artifact contents were not downloaded or independently re-inspected in this checkpoint. The same run also retained the Renderer tri-view, environment, MyCity, tactical-map, crowd, city-massing, GUI.SVG, and Drone Construction proof artifacts. All native Vulkan results remain Mesa lavapipe software-correctness evidence only; no physical-GPU, live Renderer-driven Vulkan, or AnyApp/WPF presentation claim is made.


## Exact-head revalidation — 2026-12-08

The current `development` source head `47001a982715d121356b43cdcd8e23595fbfd56a` passed [Build and test run #47998043811](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47998043811). All four jobs passed: core build/test, GUI.SVG package consumer proof, Drone Construction Renderer → Visualize → GUI.SVG frame proof, and the Mesa lavapipe Vulkan software transfer/render proof. This confirms that the documented software-Vulkan path and cross-repository CPU/SVG proofs remain green at the current source head. It does not replace the separately inspected Laboratories artifact-retention checkpoint from run #1864, nor expand any evidence boundary: no physical-GPU benchmark, live Renderer-driven Vulkan scene, or AnyApp/WPF host presentation is established.


## Borrowed host-owned Vulkan context — first foundation (2026-12-23)

The Vulkan adapter has an additive borrowed-context factory for hosts that already own a Vulkan instance/device/queue, including the OpenXR Vulkan-enable2 path required by MyVR.

- Source contract: [`VulkanBorrowedDeviceContext`](../src/GPU/Vulkan/VulkanBorrowedDeviceContext.cs).
- Factory and ownership behavior: [`VulkanGpuDevice.CreateBorrowedAsync`](../src/GPU/Vulkan/VulkanGpuDevice.cs).
- Adapter-specific lifecycle notes: [Vulkan adapter README](../src/GPU/Vulkan/README.md).

The factory accepts the host's Vulkan dispatch object, instance, physical device, logical device, graphics queue, queue-family index, queue index, and a host-owned queue-synchronization gate. It rejects missing handles, verifies the selected physical-device queue family supports graphics, and compares the supplied queue handle with the logical device's queue at the declared family/index. Every Visualize queue submission locks the exact supplied gate; all application components submitting to the shared queue must use the same gate.

The borrowed wrapper creates a Visualize-owned command pool and owns only its own child allocations. It does not destroy or device-wait-idle the host's logical device, instance, or dispatch object. On exceptional fence-wait failure, it does not impose a device-wide idle wait on the borrowed device; host-owned device-loss/recovery coordination remains the host's responsibility. The host must keep every borrowed handle alive until the wrapper and its resources have been disposed. Existing standalone owned-device factories remain separate.

**Evidence boundary:** this foundation does not yet import OpenXR swapchain images, define external-image layout/semaphore handoff, render into an eye target, or report per-eye completion. It is not a Quest presentation proof. MyVR still owns OpenXR frame pacing, swapchain acquire/wait/release, projection-layer submission, and session teardown. The exact-head build and conformance workflows are linked from [Visualize issue #39](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/39) once their results complete.

## Borrowed OpenXR image-view lifetime regression — 2026-12-29

The borrowed-image foundation now has an explicit managed-wrapper teardown guard. When the owning `VulkanGpuDevice` is disposed, each tracked `VulkanBorrowedImageView` is invalidated before Visualize destroys its native `VkImageView`. Subsequent `Handle` access and `ValidateForUse()` fail with `ObjectDisposedException`; repeated wrapper disposal is harmless. This closes the stale-managed-handle lifetime defect, not the rendering handoff.

Regression coverage is in `tests/TheSingularityWorkshop.Visualize.Tests/VulkanBorrowedImageViewTests.cs`. Exact-head Build and test passed on source `cb454d01f4c04d023e37269fcb67de7e3d17d289` ([run 52455250761](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/52455250761)); the observer-driven Renderer proof ([run 52455250474](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/52455250474)) and Capsule Clinic proof ([run 52455250428](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/52455250428)) also passed. Sith Policy failed because the repository has four branches; no branch was changed.

**Still absent:** borrowed-target draw submission, a render-pass/framebuffer compatible with runtime-owned color/depth resources, explicit external image layout and queue-ownership transitions, and a completion token/fence contract that lets MyVR release an acquired image only after GPU work is complete. The current `RenderIndexedAsync` / `RenderFrameAsync` path remains an owned-offscreen-image path and must not be represented as OpenXR presentation.
