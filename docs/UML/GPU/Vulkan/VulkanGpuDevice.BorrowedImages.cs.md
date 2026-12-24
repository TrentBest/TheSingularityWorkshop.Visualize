# `src/GPU/Vulkan/VulkanGpuDevice.BorrowedImages.cs` — create and retire borrowed image views

This partial adds a tracked set of Visualize-owned `VulkanBorrowedImageView` instances to `VulkanGpuDevice`.

`CreateBorrowedImageView(target)` runs under the device synchronization lock. It rejects a disposed device, validates the target's live acquisition lease and metadata, and checks that the target queue-family index matches this Visualize device. It then creates a 2D or 2D-array image view according to the declared layer count, using the supplied format and subresource range. The newly created view is tracked and returned with its swapchain generation and image index.

`DisposeBorrowedImageView(view)` also runs under the device lock. It ignores views already untracked or a disposed device; otherwise it removes the view from the tracked set and destroys the image view. It does not destroy or transition the host-owned image.

```mermaid
classDiagram
  class VulkanGpuDevice {
    HashSet~VulkanBorrowedImageView~ borrowedImageViews
    CreateBorrowedImageView(target) VulkanBorrowedImageView
    DisposeBorrowedImageView(view)
  }
  class VulkanBorrowedImageTarget
  class VulkanBorrowedImageView
  VulkanGpuDevice --> VulkanBorrowedImageTarget : validates
  VulkanGpuDevice o-- VulkanBorrowedImageView : tracks
  VulkanBorrowedImageView ..> VulkanGpuDevice : Dispose callback
```

The current implementation creates and destroys the view only. It does not import external synchronization primitives, transition the runtime image layout, transfer queue-family ownership, submit rendering, or manage swapchain acquire/release. A caller must coordinate GPU completion and host swapchain lifetime around view disposal.
