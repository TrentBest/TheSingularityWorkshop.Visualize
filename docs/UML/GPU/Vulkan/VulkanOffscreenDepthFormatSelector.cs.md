# `src/GPU/Vulkan/VulkanOffscreenDepthFormatSelector.cs` — depth attachment format policy

The file defines `VulkanOffscreenDepthFormatSupport` and deterministically prefers D32_SFLOAT, falling back to D16_UNORM when optimal tiling supports depth/stencil attachment use. It throws when neither candidate is supported.

```mermaid
classDiagram
  class VulkanOffscreenDepthFormatSupport
  class VulkanOffscreenDepthFormatSelector {
    Select(supportedFormats) Format
  }
  VulkanGpuDevice ..> VulkanOffscreenDepthFormatSelector
  VulkanOffscreenDepthFormatSelector --> VulkanOffscreenDepthFormatSupport
```

This is capability selection only; image allocation, view creation, render-pass use, and depth testing occur elsewhere.
