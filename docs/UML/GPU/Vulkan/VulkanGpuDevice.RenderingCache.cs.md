# `src/GPU/Vulkan/VulkanGpuDevice.RenderingCache.cs` — reusable graphics pipeline resources

The partial owns two device-scoped caches. Graphics pipeline resources are keyed by color/depth formats, framebuffer extent, and SHA-256 fingerprints of the vertex and fragment SPIR-V modules, allowing offscreen and borrowed-target rendering to reuse the render pass, pipeline layout, and graphics pipeline. Small immutable workload buffers are keyed by usage, byte length, and SHA-256 content fingerprint, allowing the stereo smoke workload to reuse vertex, index, and instance uploads across both eyes and subsequent frames. Buffer caching is bounded to 32 entries of at most 64 KiB each; larger or compute-written instance buffers remain per-submission resources. Each target still gets its own framebuffer and each submission retains its own fence.

The cache is retired by `VulkanGpuDevice.DisposeAsync` after the device's frame work has completed. Extent is part of the key because the current pipeline bakes viewport and scissor dimensions rather than using dynamic state.

```mermaid
classDiagram
  class VulkanGpuDevice {
    Dictionary~VulkanGraphicsPipelineKey,VulkanGraphicsPipelineResources~ _graphicsPipelineCache
    Dictionary~VulkanStaticBufferKey,VulkanGpuBuffer~ _staticBufferCache
    GetOrCreateStaticBuffer(data,usage,name)
    DisposeGraphicsPipelineCache()
    DisposeStaticBufferCache()
  }
  class VulkanStaticBufferKey {
    GpuBufferUsage Usage
    int ByteLength
    string Name
    string ContentHash
  }
  class VulkanGraphicsPipelineKey {
    Format ColorFormat
    Format DepthFormat
    uint Width
    uint Height
    string VertexShaderHash
    string FragmentShaderHash
  }
  class VulkanGraphicsPipelineResources {
    Pipeline Pipeline
    PipelineLayout PipelineLayout
    RenderPass RenderPass
  }
  VulkanGpuDevice o-- VulkanGraphicsPipelineResources
  VulkanGpuDevice ..> VulkanGraphicsPipelineKey
```
