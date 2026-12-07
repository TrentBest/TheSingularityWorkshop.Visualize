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
7. Write a deterministic manifest containing the source fixture/facility/experiment/model versions, semantic-to-Visualizer/resource mapping, scene revision, adapter/queue identity, source commit and Actions run identity, workload SHA-256, and pixel-readback SHA-256 values.
8. Preserve raw 64×64 pixel readbacks for indexed instancing, compute-to-render, and reversed-depth order.

The proof uses illustrative geometry and fixed presentation colors to make identity-to-draw mapping observable. It is not a scientific visualization of the fixture's 24 W / 120 J result, and it does not recalculate the Physics model.

## Reproduce in CI

The Build and test Visualize workflow:

- installs the Vulkan loader, Mesa lavapipe, Vulkan tools, and shader compiler;
- sparse-checks out the Laboratories specimen folder;
- sets LABORATORY_SPECIMEN_PATH and VULKAN_SHADER_DIR;
- compiles the vertex, fragment, and compute shaders;
- runs this proof harness;
- records the explicit SOFTWARE_VULKAN_ONLY evidence classification.

The four-job integration result is [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226), including Vulkan job 146328220089. The current workflow also uploads a laboratory-scene-pixel-proof artifact containing manifest.json and the raw RGBA readbacks; that artifact retention is being validated on the latest source revision.

## What this proves

- A versioned cross-repository scientific specimen can be consumed without copying its semantic source values into a Visualize-owned duplicate.
- Three distinct scientific semantic IDs survive the public Visualize scene/frame/resource/workload path.
- The resulting encoded workload reaches the existing offscreen Vulkan indexed-instancing renderer.
- Pixel assertions cover indexed instancing, same-queue compute-to-render, and order-independent depth occlusion on Mesa lavapipe.
- The workflow artifact preserves the exact source-to-entity/resource mapping, workload digest, adapter and queue class, source/run identity, and raw pixel bytes for later inspection.

## What this does not prove

- Physical GPU execution or performance.
- A scientifically validated model or physical instrumentation.
- A live Renderer-driven Vulkan scene; the Renderer adapter companion proofs remain CPU/SVG.
- AnyApp/WPF or other host-window presentation.
- Production materials, lighting, camera composition, or a complete general-purpose rendering pipeline.

Those are separate implementation and evidence gates. Keep the software-Vulkan classification visible wherever this proof is presented.
