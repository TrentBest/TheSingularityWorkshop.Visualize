# `src/GPU/Vulkan/VulkanGpuDevice.BorrowedDepthAttachments.cs` — borrowed depth allocation and retirement

This partial adds the depth-resource lifecycle to `VulkanGpuDevice`. `CreateBorrowedDepthAttachment` validates a currently leased color view, confirms device support for the chosen depth format, allocates a matching Visualize-owned depth image/view, and reuses an existing resource for the same generation/index. `DisposeBorrowedDepthAttachments` retires one generation after the host has proven GPU completion; device disposal retires any remaining attachments.

```mermaid
classDiagram
  class VulkanGpuDevice {
    CreateBorrowedDepthAttachment(colorImage)
    DisposeBorrowedDepthAttachments(generation)
    DisposeBorrowedDepthAttachment(attachment)
  }
  VulkanGpuDevice o-- VulkanBorrowedDepthAttachment
  VulkanGpuDevice ..> VulkanBorrowedImageView : validates color lease
  VulkanGpuDevice ..> VulkanMemoryTypeSelector : device-local allocation
```

This partial allocates and retires depth resources; the rendering partial consumes them through the shared render-target description.
