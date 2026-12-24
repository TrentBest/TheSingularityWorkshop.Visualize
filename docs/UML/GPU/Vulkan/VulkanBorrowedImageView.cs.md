# `src/GPU/Vulkan/VulkanBorrowedImageView.cs` — Visualize-owned view, host-owned image

`VulkanBorrowedImageView` wraps an image-view handle created by Visualize over a host/runtime-owned Vulkan image. It retains the swapchain-generation identity and image index for which the view was created.

The wrapper is disposable and uses an atomic owner exchange so disposal is idempotent. Disposal delegates to `VulkanGpuDevice.DisposeBorrowedImageView`, which destroys only the Visualize-owned image view. It never destroys the underlying runtime image. The host must ensure all GPU commands using the view have completed and dispose the view before destroying its swapchain.

```mermaid
classDiagram
  class VulkanBorrowedImageView {
    ImageView Handle
    object SwapchainGeneration
    uint ImageIndex
    Dispose()
    IsDisposed
  }
  VulkanBorrowedImageView --> VulkanGpuDevice : disposal callback
  VulkanGpuDevice ..> VulkanBorrowedImageView : tracks owned views
  VulkanBorrowedImageView ..> HostRuntime : references host image generation/index
```

This type does not own synchronization, image layout, swapchain lifetime, or the underlying image/memory. Those remain host responsibilities.
