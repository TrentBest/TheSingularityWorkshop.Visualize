# `src/GPU/Vulkan/VulkanGpuDevice.Rendering.cs` — offscreen graphics and compute-to-render path

This partial renders indexed workloads and complete ordered `VisualizerFrameWorkload` frames into an owned offscreen color/depth image, returning pixel readback. The frame path consumes position-only XYZ vertices, uint32 indices, the 80-byte matrix+RGBA instance stream, and the preserved host-supplied `VisualizerView`. A 128-byte vertex-stage push-constant range carries row-major System.Numerics view and projection matrices; the vertex shader composes projection × view × world × position. Legacy single-draw entry points supply identity view/projection. The backend builds render-pass/framebuffer and depth-tested graphics pipeline resources, submits indexed-instanced or ordered multi-draw commands, and reads pixels back after synchronization. An optional compute path dispatches against the instance storage buffer and inserts a same-queue compute-write to vertex-attribute-read dependency before drawing.

```mermaid
classDiagram
  class VulkanGpuDevice {
    RenderIndexedAsync(image,workload,vertexSpirV,fragmentSpirV)
    RenderIndexedWithComputeAsync(image,workload,computeSpirV,vertexSpirV,fragmentSpirV)
    RenderFrameAsync(image,frameWorkload,vertexSpirV,fragmentSpirV)
    RenderIndexedCoreAsync()
    SubmitImageTransition()
    SubmitImageReadback()
  }
  VulkanGpuDevice ..> VulkanOffscreenImage
  VulkanGpuDevice ..> VisualizerWorkloadBytes
  VulkanGpuDevice ..> VisualizerFrameWorkload
  VisualizerFrameWorkload --> VisualizerView
  VulkanGpuDevice ..> VulkanGpuBuffer
```

The methods are source implementation, but proof status is revision-specific: cite the exact-head CI run and its pixel assertions before claiming verified behavior. The frame proof also needs a non-identity view-transform pixel assertion to establish camera consumption. Software Vulkan pixel proof does not imply physical-GPU performance or desktop presentation.
