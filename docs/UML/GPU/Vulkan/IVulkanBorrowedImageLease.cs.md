# `src/GPU/Vulkan/IVulkanBorrowedImageLease.cs` — live host acquisition proof

`IVulkanBorrowedImageLease` is a host-implemented, per-use validity check for a runtime-owned Vulkan swapchain image. `IsUsableFor(swapchainGeneration, imageIndex)` must return true only while that exact image is acquired, successfully waited, and not released. The host implementation must invalidate the lease after release, swapchain-generation replacement, or session teardown.

Visualize does not call OpenXR and does not own the lease implementation. The lease is supplied through `VulkanBorrowedImageTarget` and checked immediately before the borrowed image is used. It is a proof of current acquisition state, not a transfer of image or memory ownership.

```mermaid
classDiagram
  class IVulkanBorrowedImageLease {
    <<interface>>
    IsUsableFor(swapchainGeneration,imageIndex) bool
  }
  class HostRuntime {
    acquiredAndWaitedImage
    releaseOrInvalidate()
  }
  class VulkanBorrowedImageTarget
  HostRuntime ..|> IVulkanBorrowedImageLease : implements
  VulkanBorrowedImageTarget --> IVulkanBorrowedImageLease : validates
```

A lease returning true is scoped to the exact generation and index passed to it. It must not be treated as a general session-ready flag or reused to authorize a different image.
