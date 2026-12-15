# Laboratories-backed Vulkan scene-to-pixel proof

This executable proof consumes the Laboratories-owned deterministic source projection, creates two source-provenanced frames with the real Renderer event-horizon observer policy, adapts the selected frame through Visualize's Renderer adapter, resolves its resource catalog, and drives the encoded workload into the existing offscreen Vulkan indexed-instancing path.

## Shared input

CI sparse-checks out only the Laboratories ScientificSceneSpecimen folder and passes its specimen.json to this harness. The source fixture and its scientific/evidence boundary are documented by [Singularity Laboratories](https://github.com/TrentBest/TheSingularityWorkshop.SingularityLaboratories/tree/development/samples/ScientificSceneSpecimen).

The fixture describes a deterministic educational electrical/thermal model. Its facility, apparatus, instruments, and channels are illustrative. The expected observations are regression expectations produced and verified by the Laboratories Physics adapter tests; they are not physical measurements, telemetry, calibrated equipment, validated engineering predictions, or safety certification.

## Visualize execution path

1. Read and validate the specimen schema, evidence classification, experiment identity, and declared expected observation.
2. Resolve the stable semantic IDs for the resistive load, lumped thermal body, and electrical meter.
3. Project the exact specimen bytes into a graphics-free Laboratories source snapshot with an explicit monotonic source revision and SHA-256 revision token.
4. Build two actual Renderer RenderFrames from that source identity using Renderer.ObserverDistance.Select at two observer positions; verify that the selected representations change.
5. Preserve Renderer entity and part identity plus source revision through the Visualize-owned RendererFrameAdapter; explicitly map resource IDs into the Visualize catalog.
6. Resolve the adapted frame with VisualizerFrameResolver and encode each resolved draw through VisualizerWorkloadEncoder.
7. Combine the encoded arrays and submit that workload to VulkanGpuDevice.RenderIndexedAsync on the selected Mesa lavapipe software Vulkan adapter.
8. Verify indexed-instanced pixels and background, compute-to-render output, and depth occlusion after reversing near/far submission order.
9. Preserve three raw 64×64 RGBA readbacks and three normalized RGBA8 PNG images:
   - `indexed-instanced.rgba` / `indexed-instanced.png`
   - `compute-to-render.rgba` / `compute-to-render.png`
   - `depth-order-reversed.rgba` / `depth-order-reversed.png`
10. Validate each PNG before retention: signature, IHDR dimensions/format, chunk CRCs, zlib payload, scanline filters, and byte-for-byte equality with the normalized source pixels.
11. Write a deterministic manifest containing the source fixture/facility/experiment/model versions, SHA-256 source revision, observer-dependent Renderer selections, entity/part-to-Visualizer/resource mapping, adapter/queue identity, source commit and Actions run identity, workload SHA-256, raw pixel-readback SHA-256 values, and PNG SHA-256 values.

The proof uses illustrative geometry, fixed presentation colors, and deterministic observer/subject positions to make identity-to-draw mapping observable. The current resource fixture gives Interactive/Near/Distant distinct geometry-resource IDs and 9/6/3-index budgets by repeating the same deterministic triangle 3/2/1 times. This makes selected workload bytes change with Renderer representation while preserving stable pixel assertions; production LOD geometry and live host camera/scene integration remain separate work. It is not a scientific visualization of the fixture's 24 W / 120 J result, and it does not recalculate the Physics model.

## Reproduce in CI

The Build and test Visualize workflow:

- installs the Vulkan loader, Mesa lavapipe, Vulkan tools, and shader compiler;
- checks out the Laboratories specimen projection and the current Renderer source plus its development-source dependencies;
- sets `LABORATORY_SPECIMEN_PATH` and `VULKAN_SHADER_DIR`;
- compiles the vertex, fragment, and compute shaders;
- runs this proof harness;
- validates the manifest's semantic mappings, resource/draw ranges, PNG signatures and hashes, raw readback sizes and hashes;
- uploads `manifest.json`, all three raw RGBA readbacks, and all three PNG images as the `laboratory-scene-pixel-proof` artifact, failing if the artifact directory is empty.

The four-job integration result [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226) passed the original Laboratories-backed pixel proof, but predates the PNG and artifact-retention implementation. The first later exact-head run [Build and test #1848](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47756679815) exposed a compile-time mismatch: unsigned offscreen image dimensions were passed to PNG helpers that require integers, so its artifact-upload step was skipped. The correction uses checked conversions. The corrected source passed the Vulkan proof, manifest validator, and artifact upload in [Build and test #1864](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47932446102), Vulkan job 147024149514. Artifact `laboratory-scene-pixel-proof` (ID `16109343522`) was downloaded and inspected: it contains `manifest.json`, all three raw 64×64 RGBA readbacks, and all three normalized PNGs. The manifest records `SOFTWARE_VULKAN_ONLY` and the three expected Laboratories semantic IDs. PNG hashes and raw-readback hashes match the manifest. This closes artifact retention for source commit `149a4c656d7c5b9dd41887b7ead749d1a7250cb5`.

## What this proves

- A versioned cross-repository scientific specimen can be projected without copying its semantic source values into a Visualize-owned duplicate.
- The real Renderer event-horizon policy changes selected representations when the observer moves.
- Three distinct scientific semantic IDs and their Renderer entity/part identities survive source-provenanced adaptation and Visualize resource resolution.
- The resulting encoded workload reaches the existing offscreen Vulkan indexed-instancing renderer.
- Pixel assertions cover indexed instancing, same-queue compute-to-render, and order-independent depth occlusion on Mesa lavapipe.
- The harness generates and internally round-trip-validates normalized PNG evidence while preserving the original raw pixel bytes.
- The workflow retained the exact source-to-entity/resource mapping, workload digest, adapter and queue class, source/run identity, raw pixel bytes, and PNG images in artifact `laboratory-scene-pixel-proof` (ID `16109343522`) from [Build and test #1864](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47932446102). The downloaded artifact was inspected and its manifest hashes were checked against the retained files.

## What this does not prove

- Physical GPU execution or performance.
- A scientifically validated model or physical instrumentation.
- A live host-driven Renderer/Vulkan scene: this is a deterministic Renderer contract fixture with a software-Vulkan backend, not a host camera feed or live physical environment.
- AnyApp/WPF or other host-window presentation.
- Production materials, lighting, camera composition, or a complete general-purpose rendering pipeline.

Those are separate implementation and evidence gates. Keep the software-Vulkan classification visible wherever this proof is presented.


## Renderer-driven Laboratories handoff — 2026-12-15

The proof now consumes Laboratories' exact-byte source projection and exercises the current Renderer source contract in the same Vulkan job. It builds two Renderer frames from a deterministic observer sample, checks the event-horizon representation change, preserves source revision and entity/part IDs through the Visualize adapter, resolves the explicit resource catalog, and submits the resulting encoded workload to the existing lavapipe path. The workflow validator checks the machine-readable handoff manifest in addition to the existing pixel and hash evidence. This update has not yet passed exact-head CI; do not treat the queued workflow as a green result.

## Exact-head rerun — 2026-12-07

The corrected PNG dimension conversions and semantic-identity selector are present in development source `d6c2c84f323e04675077e1edf73d420dd2d5280f`. Exact-head [Build and test run 47763296527](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47763296527), Vulkan job `146442598506`, completed the upload/readback, compute-to-render, indexed-draw, manifest-validation, and artifact-upload steps successfully on Mesa lavapipe. GitHub lists `laboratory-scene-pixel-proof` as artifact ID `16035323306` (3,501 bytes; expires 2027-03-07). This checkpoint verifies successful upload and artifact listing, not a fresh download/content inspection. Preserve the `SOFTWARE_VULKAN_ONLY` classification; this is not physical-GPU performance, scientific measurement, a live Renderer-driven Vulkan scene, or host-window presentation.


## Exact-head verification — 2026-12-15

The Laboratories-backed extension passed on Visualize development head `a6ba5b0229c7fd66f3a945eb37a39cfa378b6dc6` in [Build and test #49441796030](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796030). Its `vulkan-software-transfer-proof` job completed native upload/readback, compute-to-render, indexed draw, manifest validation, and artifact upload. The separately triggered [observer proof #49441796247](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796247), [Capsule Clinic #49441796061](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796061), and [Sith Policy #49441796035](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796035) also passed.

Artifact `laboratory-scene-pixel-proof` (ID `16833666560`) was downloaded and inspected. It contains `manifest.json`, three 64×64 RGBA readbacks, and three PNG images. The manifest SHA-256 values match the retained files. It records source specimen digest `4c9d643caeba939e67bec2fc0f4beeb82812ba4f47c3f4ccbe922828ec67bafe`, source revision 1, source commit `a6ba5b0229c7fd66f3a945eb37a39cfa378b6dc6`, workflow run `49441796030`, software adapter `llvmpipe (LLVM 20.1.2, 256 bits)`, `SOFTWARE_VULKAN_ONLY`, observer-dependent representation change and selected index work (18 → 12), semantic/entity/part/resource mappings, and workload digest. This closes artifact retention and content inspection for this exact run.

**Evidence boundary remains unchanged:** deterministic educational-model fixture, illustrative geometry, repeated-triangle representation budgets, and Mesa lavapipe software-Vulkan correctness. This does not establish production LOD mesh generation, physical-GPU performance, scientific measurement/validation, a live host camera/scene, or host-window presentation. The earlier queued-status notes above are historical checkpoints superseded by this exact-head result.
