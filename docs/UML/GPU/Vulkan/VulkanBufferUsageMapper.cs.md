# `src/GPU/Vulkan/VulkanBufferUsageMapper.cs` — usage translation

`Map(GpuBufferUsage)` translates each known API-neutral bit into the matching Vulkan buffer usage flag. ShaderRead and ShaderWrite both require Vulkan storage-buffer usage. Empty or unknown bits are rejected.

```mermaid
classDiagram
  class VulkanBufferUsageMapper {
    Map(usage) BufferUsageFlags
  }
  VulkanBufferUsageMapper ..> GpuBufferUsage
  VulkanBufferUsageMapper ..> BufferUsageFlags
```

The mapper does not allocate a buffer or establish memory visibility; those operations belong to `VulkanGpuDevice`.
