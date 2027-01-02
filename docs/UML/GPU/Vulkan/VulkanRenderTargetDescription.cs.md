# `src/GPU/Vulkan/VulkanRenderTargetDescription.cs` — non-owning framebuffer target contract

`VulkanRenderTargetDescription` is an internal immutable descriptor of the color/depth image views, extent, formats, and layer count used to construct a framebuffer. It never owns the referenced images or views. Offscreen targets derive both attachments from `VulkanOffscreenImage`; borrowed targets combine a leased runtime color view with a matching Visualize-owned `VulkanBorrowedDepthAttachment`.

```mermaid
classDiagram
  class VulkanRenderTargetDescription {
    ImageView ColorView
    Extent2D Extent
    Format ColorFormat
    ImageView DepthView
    Format DepthFormat
    uint LayerCount
    FromOffscreen(image)
    FromBorrowedColor(image,depth)
    RequireDepthAttachment()
  }
  VulkanRenderTargetDescription ..> VulkanOffscreenImage : offscreen source
  VulkanRenderTargetDescription ..> VulkanBorrowedImageView : borrowed color
  VulkanRenderTargetDescription ..> VulkanBorrowedDepthAttachment : borrowed depth
  VulkanGpuDevice.Rendering ..> VulkanRenderTargetDescription : framebuffer input
```

A borrowed color-only target remains invalid for the current depth-tested renderer until a generation/index-compatible depth resource is supplied.
