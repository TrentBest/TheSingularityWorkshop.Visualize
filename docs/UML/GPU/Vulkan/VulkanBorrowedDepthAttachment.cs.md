# `src/GPU/Vulkan/VulkanBorrowedDepthAttachment.cs` — generation-scoped depth resource

`VulkanBorrowedDepthAttachment` owns a Visualize-created depth image, device-local memory allocation, and depth image view. It is paired with one host-owned borrowed color image by opaque swapchain-generation identity, image index, extent, and array-layer count.

`ValidateFor` rejects disposed resources, cross-device pairings, stale generation/index pairings, and extent/layer mismatches. Disposal destroys only the depth view, image, and allocation. The host must prove GPU completion before disposing the resource or retiring its swapchain generation.

```mermaid
classDiagram
  class VulkanBorrowedDepthAttachment {
    object SwapchainGeneration
    uint ImageIndex
    Extent2D Extent
    uint LayerCount
    Format Format
    ulong AllocationSize
    bool IsDisposed
    ValidateFor(colorImage)
    Dispose()
  }
  VulkanGpuDevice o-- VulkanBorrowedDepthAttachment : owns and retires
  VulkanBorrowedDepthAttachment ..> VulkanBorrowedImageView : validates exact pairing
  VulkanBorrowedDepthAttachment ..> HostRuntime : generation identity only
```

The depth image is not an OpenXR swapchain image and does not transfer ownership of the paired runtime color image.
