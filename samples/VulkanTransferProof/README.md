# Laboratories-backed Vulkan scene-to-pixel proof

This executable proof consumes the shared, versioned Laboratories specimen and drives its semantic identities through Visualize's public scene/frame/resource/workload contracts into the existing offscreen Vulkan indexed-instancing path.

## Shared input

CI sparse-checks out only the Laboratories ScientificSceneSpecimen folder and passes its specimen.json to this harness. The source fixture and its scientific/evidence boundary are documented by [Singularity Laboratories](https://github.com/TrentBest/TheSingularityWorkshop.SingularityLaboratories/tree/development/samples/ScientificSceneSpecimen).

The fixture describes a deterministic educational electrical/thermal model. Its facility, apparatus, instruments, and channels are illustrative. The expected observations are regression expectations produced and verified by the Laboratories Physics adapter tests; they are not physical measurements, telemetry, calibrated equipment, validated engineering predictions, or safety certification.

## Visualize execution path

1. Read and validate the specimen schema, evidence classification, experiment identity, and declared expected observation.
2. Resolve the stable semantic IDs for the resistive load, lumped thermal body, and electrical meter.
3. Derive stable VisualizerEntityId values from those semantic IDs. Keep scientific identity distinct from geometry, material, and instance resource IDs.
4. Build a VisualizerSceneSnapshot, create a fixed-observer frame, resolve it with VisualizerFrameResolver, and encode each resolved draw through VisualizerWorkloadEncoder.
5. Combine the encoded arrays and submit that workload to VulkanGpuDevice.RenderIndexedAsync on the selected Mesa lavapipe software Vulkan adapter.
6. Verify indexed-instanced pixels and background, compute-to-render output, and depth occlusion after reversing near/far submission order.
7. Preserve three raw 64×64 RGBA readbacks and three normalized RGBA8 PNG images:
   - `indexed-instanced.rgba` / `indexed-instanced.png`
   - `compute-to-render.rgba` / `compute-to-render.png`
   - `depth-order-reversed.rgba` / `depth-order-reversed.png`
8. Validate each PNG before retention: signature, IHDR dimensions/format, chunk CRCs, zlib payload, scanline filters, and byte-for-byte equality with the normalized source pixels.
9. Write a deterministic manifest containing the source fixture/facility/experiment/model versions, semantic-to-Visualizer/resource mapping, scene revision, adapter/queue identity, source commit and Actions run identity, workload SHA-256, raw pixel-readback SHA-256 values, and PNG SHA-256 values.

The proof uses illustrative geometry and fixed presentation colors to make identity-to-draw mapping observable. It is not a scientific visualization of the fixture's 24 W / 120 J result, and it does not recalculate the Physics model.

## Reproduce in CI

The Build and test Visualize workflow:

- installs the Vulkan loader, Mesa lavapipe, Vulkan tools, and shader compiler;
- sparse-checks out the Laboratories specimen folder;
- sets `LABORATORY_SPECIMEN_PATH` and `VULKAN_SHADER_DIR`;
- compiles the vertex, fragment, and compute shaders;
- runs this proof harness;
- validates the manifest's semantic mappings, resource/draw ranges, PNG signatures and hashes, raw readback sizes and hashes;
- uploads `manifest.json`, all three raw RGBA readbacks, and all three PNG images as the `laboratory-scene-pixel-proof` artifact, failing if the artifact directory is empty.

The four-job integration result [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226) passed the original Laboratories-backed pixel proof, but predates the PNG and artifact-retention implementation. The first later exact-head run [Build and test #1848](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47756679815) exposed a compile-time mismatch: unsigned offscreen image dimensions were passed to PNG helpers that require integers, so its artifact-upload step was skipped. The correction uses checked conversions. The corrected source passed the Vulkan proof, manifest validator, and artifact upload in [Build and test #1864](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47932446102), Vulkan job 147024149514. Artifact `laboratory-scene-pixel-proof` (ID `16109343522`) was downloaded and inspected: it contains `manifest.json`, all three raw 64×64 RGBA readbacks, and all three normalized PNGs. The manifest records `SOFTWARE_VULKAN_ONLY` and the three expected Laboratories semantic IDs. PNG hashes and raw-readback hashes match the manifest. This closes artifact retention for source commit `149a4c656d7c5b9dd41887b7ead749d1a7250cb5`.

## What this proves

- A versioned cross-repository scientific specimen can be consumed without copying its semantic source values into a Visualize-owned duplicate.
- Three distinct scientific semantic IDs survive the public Visualize scene/frame/resource/workload path.
- The resulting encoded workload reaches the existing offscreen Vulkan indexed-instancing renderer.
- Pixel assertions cover indexed instancing, same-queue compute-to-render, and order-independent depth occlusion on Mesa lavapipe.
- The harness generates and internally round-trip-validates normalized PNG evidence while preserving the original raw pixel bytes.
- The workflow retained the exact source-to-entity/resource mapping, workload digest, adapter and queue class, source/run identity, raw pixel bytes, and PNG images in artifact `laboratory-scene-pixel-proof` (ID `16109343522`) from [Build and test #1864](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47932446102). The downloaded artifact was inspected and its manifest hashes were checked against the retained files.

## What this does not prove

- Physical GPU execution or performance.
- A scientifically validated model or physical instrumentation.
- A live Renderer-driven Vulkan scene; the Renderer adapter companion proofs remain CPU/SVG.
- AnyApp/WPF or other host-window presentation.
- Production materials, lighting, camera composition, or a complete general-purpose rendering pipeline.

Those are separate implementation and evidence gates. Keep the software-Vulkan classification visible wherever this proof is presented.


## Exact-head rerun — 2026-12-07

The corrected PNG dimension conversions and semantic-identity selector are present in development source `d6c2c84f323e04675077e1edf73d420dd2d5280f`. Exact-head [Build and test run 47763296527](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47763296527), Vulkan job `146442598506`, completed the upload/readback, compute-to-render, indexed-draw, manifest-validation, and artifact-upload steps successfully on Mesa lavapipe. GitHub lists `laboratory-scene-pixel-proof` as artifact ID `16035323306` (3,501 bytes; expires 2027-03-07). This checkpoint verifies successful upload and artifact listing, not a fresh download/content inspection. Preserve the `SOFTWARE_VULKAN_ONLY` classification; this is not physical-GPU performance, scientific measurement, a live Renderer-driven Vulkan scene, or host-window presentation.
