# `src/GPU/Vulkan/VulkanOffscreenImage.cs` — paired color/depth attachment ownership

`VulkanOffscreenImage` owns color and depth images, dedicated allocations and image views, dimensions, formats, allocation sizes, and the last fence-completed color layout. Its initial color layout is Undefined. Async disposal delegates to the owner; native teardown destroys image views before images and allocations.

```mermaid
classDiagram
  class VulkanOffscreenImage {
    uint Width
    uint Height
    Format Format
    ImageLayout CurrentLayout
    Format DepthFormat
    ulong DepthAllocationSize
    bool IsDisposed
    SetCurrentLayout(layout)
    DestroyNative(vk,device)
    DisposeAsync()
  }
  VulkanGpuDevice o-- VulkanOffscreenImage
```

The resource owns attachments, not command submission. Layout transitions and rendering are explicit device operations.
