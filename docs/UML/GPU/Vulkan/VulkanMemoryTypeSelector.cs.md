# `src/GPU/Vulkan/VulkanMemoryTypeSelector.cs` — required/preferred memory policy

`Find(memoryProperties, typeFilter, requiredProperties, preferredProperties)` scans only memory types allowed by the resource's compatibility mask. It first seeks a type satisfying required plus preferred flags, then falls back to required flags alone. Empty/out-of-range filters and impossible requirements are rejected.

```mermaid
classDiagram
  class VulkanMemoryTypeSelector {
    Find(memoryProperties,typeFilter,required,preferred) uint
  }
  VulkanGpuDevice ..> VulkanMemoryTypeSelector
```

This is deterministic selection policy; it does not allocate memory or imply that a particular heap is universally device-local.
