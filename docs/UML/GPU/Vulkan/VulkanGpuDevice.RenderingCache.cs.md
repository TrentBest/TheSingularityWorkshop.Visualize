# `src/GPU/Vulkan/VulkanGpuDevice.RenderingCache.cs` — reusable graphics pipeline resources

The partial owns a device-scoped cache of graphics pipeline resources keyed by color/depth formats, framebuffer extent, and SHA-256 fingerprints of the vertex and fragment SPIR-V modules. This lets offscreen and borrowed-target rendering reuse the same render pass, pipeline layout, and graphics pipeline across frames while each target still gets its own framebuffer and each submission retains its own fence.

The cache is retired by `VulkanGpuDevice.DisposeAsync` after the device's frame work has completed. Extent is part of the key because the current pipeline bakes viewport and scissor dimensions rather than using dynamic state.

```mermaid
classDiagram
  class VulkanGpuDevice {
    Dictionary~VulkanGraphicsPipelineKey,VulkanGraphicsPipelineResources~ _graphicsPipelineCache
    DisposeGraphicsPipelineCache()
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
