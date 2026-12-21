# Elemental Weaving Academy — Visualize Vulkan proof

This disposable integration proof consumes the Experience-owned Academy presentation producer and executes its ordered frame through Visualize's existing Vulkan backend.

## Ownership and source boundary

- Experiences owns the evaluated weave state, observer-perception projection, and AcademyRenderFrameFactory.
- Renderer owns the neutral RenderFrame contract and observer/source provenance.
- Visualize owns resource resolution, packed frame workload encoding, and Vulkan execution.
- The host supplies the RenderView; this proof uses a fixed deterministic view and does not fabricate tracked hands or controller poses.

The project source-links the pinned Experiences domain and factory source into this proof executable. It does not add an Experiences NuGet dependency or a production project reference.

## Executed path

AcademyPresentationSnapshot → AcademyRenderFrameFactory → RendererFrameAdapter.AdaptWithProvenance → VisualizerFrameResourcePlanner.Plan → VisualizerFrameWorkloadEncoder.Encode → VulkanGpuDevice.RenderFrameAsync

The sample checks:
- source, observer, coordinate-frame, and unit provenance;
- five visible rune anchors, two thread entities, and the manifestation sphere;
- 11 ordered draw ranges with stable entity and part IDs;
- one shared geometry snapshot per logical resource and one packed frame upload;
- five distinct rune material colors in the returned pixel buffer;
- a browser-submission v1 envelope exported from that exact adapted frame and resource catalog, retaining source/observer/spatial provenance and ordered entity/part identities.

## Evidence boundary

CI selects Mesa lavapipe and labels the result SOFTWARE_VULKAN_ONLY. The readback demonstrates software-Vulkan execution and pixel correctness. It does not establish physical-GPU performance, browser WebGPU, AnyApp/WPF presentation, MyVR/OpenXR integration, or Quest hardware behavior.

The proof emits:
- academy-frame.rgba — raw backend-format readback;
- academy-frame.ppm — normalized RGB image;
- academy-frame-submission.json — the producer-backed browser transport envelope;
- manifest.json — source/observer/backend identity, ordered semantic draw mapping, browser submission metadata, and SHA-256 evidence.

The same CI job opens that envelope in headless Chromium WebGPU (SwiftShader software adapter), renders all 11 ordered commands, verifies source identity and aggregate index count, and captures the browser canvas PNG plus machine-readable browser evidence. This is a separate software-browser proof; it does not establish physical-GPU or Quest behavior.

## Reproduction

The Visualize vulkan-software-transfer-proof CI job installs Mesa lavapipe and compiles the deterministic shaders, then checks out the pinned Experiences source revision and runs:

~~~bash
dotnet run --project samples/AcademyVulkanProof/AcademyVulkanProof.csproj \
  --configuration Release \
  -p:WorkshopUseRepositorySources=true \
  -p:WorkshopSourceRoot="$PWD" \
  -p:WorkshopVisualizeRoot="$PWD"
~~~

Set VULKAN_SHADER_DIR to the compiled SPIR-V directory and ACADEMY_VULKAN_ARTIFACT_DIRECTORY to the desired evidence output directory.
