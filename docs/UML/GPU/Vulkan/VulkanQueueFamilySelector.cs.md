# `src/GPU/Vulkan/VulkanQueueFamilySelector.cs` — complete capability matching

`Select(queueCapabilities, requiredCapabilities)` returns the first family whose flags contain every requested capability. Empty requirements and missing matches are rejected; it does not choose a family based on partial overlap.

```mermaid
classDiagram
  class VulkanQueueFamilySelector {
    Select(queueCapabilities,requiredCapabilities) uint
  }
  VulkanGpuDevice ..> VulkanQueueFamilySelector
```

The selected family is subsequently used to create the logical device queue and command pool. Presentation support is not modeled by this selector.
