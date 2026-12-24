# `src/GPU/Vulkan/VulkanBorrowedImageTarget.cs` — borrowed runtime image descriptor

`VulkanBorrowedImageTarget` describes one host/runtime-owned Vulkan image and the metadata required to create a Visualize-owned image view: image handle, format, extent, aspect, mip and array-layer ranges, swapchain-generation identity, image index, acquisition lease, queue-family index, and current runtime image layout.

`Validate()` rejects null/zero or incompatible descriptor facts, empty/overflowing subresource ranges, an unusable acquisition lease, and an Undefined runtime layout. `ValidateFor(context)` also validates the borrowed device context and requires the image queue family to match the host graphics-binding family.

The descriptor does not transfer ownership of the image or its backing memory. Visualize must not destroy the host image, transition its layout, or change queue-family ownership.

```mermaid
classDiagram
  class VulkanBorrowedImageTarget {
    Image Image
    Format Format
    Extent2D Extent
    ImageAspectFlags Aspect
    uint BaseMipLevel
    uint LevelCount
    uint BaseArrayLayer
    uint LayerCount
    object SwapchainGeneration
    uint ImageIndex
    uint QueueFamilyIndex
    ImageLayout RuntimeLayout
    Validate()
    ValidateFor(context)
  }
  VulkanBorrowedImageTarget --> IVulkanBorrowedImageLease
  VulkanBorrowedImageTarget ..> VulkanBorrowedDeviceContext : ValidateFor
  VulkanBorrowedImageTarget ..> VulkanBorrowedImageView : describes
```

The target validates metadata and the host's current acquisition proof. It does not establish synchronization beyond that lease, perform an image-layout transition, or prove that GPU use has completed before the host releases the image.
