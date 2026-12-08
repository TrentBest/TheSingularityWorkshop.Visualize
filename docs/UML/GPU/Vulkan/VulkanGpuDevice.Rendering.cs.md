# `src/GPU/Vulkan/VulkanGpuDevice.Rendering.cs` — offscreen graphics and compute-to-render path

This partial adds indexed rendering from `VisualizerWorkloadBytes` into an owned offscreen color/depth image, returning pixel readback. The graphics path consumes position-only XYZ vertices, uint32 indices and the 80-byte matrix+RGBA instance stream; it builds render-pass/framebuffer and depth-tested graphics pipeline resources, submits indexed-instanced draws, and reads pixels back after synchronization. An optional compute path dispatches against the instance storage buffer and inserts a same-queue compute-write to vertex-attribute-read dependency before drawing.

```mermaid
classDiagram
  class VulkanGpuDevice {
    RenderIndexedAsync(image,workload,vertexSpirV,fragmentSpirV)
    RenderIndexedWithComputeAsync(image,workload,computeSpirV,vertexSpirV,fragmentSpirV)
    RenderIndexedCoreAsync()
    SubmitImageTransition()
    SubmitImageReadback()
  }
  VulkanGpuDevice ..> VulkanOffscreenImage
  VulkanGpuDevice ..> VisualizerWorkloadBytes
  VulkanGpuDevice ..> VulkanGpuBuffer
```

The methods are source implementation, but proof status is revision-specific: cite the exact-head CI run and its pixel assertions before claiming verified behavior. Software Vulkan pixel proof does not imply physical-GPU performance or desktop presentation.
