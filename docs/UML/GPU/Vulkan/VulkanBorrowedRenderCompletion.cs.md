# `src/GPU/Vulkan/VulkanBorrowedRenderCompletion.cs` — explicit GPU completion handoff

`VulkanBorrowedRenderCompletion` is returned only after `RenderBorrowedAsync` has submitted the borrowed-target draw and the Visualize-owned Vulkan fence has signaled. It carries the opaque swapchain-generation identity and exact runtime image index so the host can associate completion with its current acquisition.

```mermaid
classDiagram
  class VulkanBorrowedRenderCompletion {
    object SwapchainGeneration
    uint ImageIndex
  }
  VulkanGpuDevice ..> VulkanBorrowedRenderCompletion : returns after fence wait
  VulkanBorrowedRenderCompletion ..> OpenXRHost : authorizes matching image release
```

The result does not own or release the runtime image, and it is not a projection-layer submission result.
