# `src/GPU/Vulkan/VulkanOffscreenColorFormatSelector.cs` — color attachment/readback format policy

The file defines `VulkanOffscreenColorFormatSupport` and selects the first preferred format (R8G8B8A8_UNORM, then B8G8R8A8_UNORM) whose optimal-tiling features include color attachment, transfer destination, and transfer source. Missing support throws `NotSupportedException`.

```mermaid
classDiagram
  class VulkanOffscreenColorFormatSupport
  class VulkanOffscreenColorFormatSelector {
    Select(supportedFormats) Format
  }
  VulkanGpuDevice ..> VulkanOffscreenColorFormatSelector
  VulkanOffscreenColorFormatSelector --> VulkanOffscreenColorFormatSupport
```

The selector consumes queried capability flags; it does not create images or render.
