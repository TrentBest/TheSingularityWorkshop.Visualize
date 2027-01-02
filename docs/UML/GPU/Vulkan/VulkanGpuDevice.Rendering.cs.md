# `src/GPU/Vulkan/VulkanGpuDevice.Rendering.cs` — offscreen graphics and compute-to-render path

This partial renders indexed workloads and complete ordered `VisualizerFrameWorkload` frames into owned offscreen color/depth images, returning pixel readback. It also exposes `RenderBorrowedAsync` for one currently acquired runtime color image paired with a generation-scoped Visualize depth attachment; that path keeps the color image in `ColorAttachmentOptimal` and returns only after a submission fence signals. The frame path consumes position-only XYZ vertices, uint32 indices, the 80-byte matrix+RGBA instance stream, and the preserved host-supplied `VisualizerView`. A 128-byte vertex-stage push-constant range carries row-major System.Numerics view and projection matrices; the vertex shader composes projection × view × world × position. Legacy single-draw entry points supply identity view/projection. The backend builds render-pass/framebuffer and depth-tested graphics pipeline resources, submits indexed-instanced or ordered multi-draw commands, and reads pixels back after synchronization. An optional compute path dispatches against the instance storage buffer and inserts a same-queue compute-write to vertex-attribute-read dependency before drawing.

```mermaid
classDiagram
  class VulkanGpuDevice {
    RenderIndexedAsync(image,workload,vertexSpirV,fragmentSpirV)
    RenderIndexedWithComputeAsync(image,workload,computeSpirV,vertexSpirV,fragmentSpirV)
    RenderFrameAsync(image,frameWorkload,vertexSpirV,fragmentSpirV)
    RenderBorrowedAsync(colorView,depthAttachment,workload,vertexSpirV,fragmentSpirV,view)
    RenderIndexedCoreAsync()
    SubmitImageTransition()
    SubmitImageReadback()
  }
  VulkanGpuDevice ..> VulkanOffscreenImage
  VulkanGpuDevice ..> VulkanBorrowedImageView
  VulkanGpuDevice ..> VulkanBorrowedDepthAttachment
  VulkanGpuDevice ..> VulkanBorrowedRenderCompletion
  VulkanGpuDevice ..> VisualizerWorkloadBytes
  VulkanGpuDevice ..> VisualizerFrameWorkload
  VisualizerFrameWorkload --> VisualizerView
  VulkanGpuDevice ..> VulkanGpuBuffer
```

The graphics pipeline, pipeline layout, and render pass are reused from the device-scoped cache keyed by shader fingerprints, attachment formats, and framebuffer extent; per-image framebuffers and per-submission fences remain scoped to each render. The borrowed-target path is source-integrated into MyVR's Quest host. It now supports both a single indexed workload and an ordered multi-draw `VisualizerFrameWorkload` through `RenderBorrowedFrameAsync`, using the existing frame resource planner/workload encoder. The signed ARM64 Android APK build passed; physical Quest 2 pixel proof and external-image software/device proof remain outstanding. The methods are source implementation, but proof status is revision-specific: cite the exact-head CI run and its pixel assertions before claiming verified behavior. The frame proof also needs a non-identity view-transform pixel assertion to establish camera consumption. Software Vulkan pixel proof does not imply physical-GPU performance or desktop presentation.
