# `src/GPU/Vulkan/VulkanBorrowedDeviceContext.cs` — host-owned Vulkan context contract

`VulkanBorrowedDeviceContext` is the explicit handoff descriptor used when Visualize wraps a Vulkan device created and owned by an external host. It carries the dispatch object, instance, physical device, logical device, graphics queue, queue-family index, queue index, and the host-owned synchronization object shared by every component that submits work to that same queue.

The host retains ownership of all supplied Vulkan handles and the dispatch object. It must keep them valid until the borrowed `VulkanGpuDevice` and every Visualize-owned child resource have been disposed. Visualize owns only the resources it creates for its work, including its command pool and child allocations; disposing the borrowed wrapper must not destroy the host's device, instance, or dispatch object.

The synchronization object is not an advisory token. Vulkan queue submission requires external synchronization, so the host and Visualize must use the exact same object to serialize submissions to that same queue. A private Visualize-only lock does not protect submissions made by other host components.

`Validate()` rejects missing dispatch/synchronization objects and null Vulkan handles before native work begins. The borrowed factory additionally verifies that the declared queue family supports graphics and that the retrieved queue at the declared family/index matches the supplied queue handle.

```mermaid
classDiagram
  class VulkanBorrowedDeviceContext {
    +Vk Api
    +Instance Instance
    +PhysicalDevice PhysicalDevice
    +Device Device
    +Queue GraphicsQueue
    +uint QueueFamilyIndex
    +object QueueSynchronization
    +uint QueueIndex
    +Validate()
  }
  VulkanBorrowedDeviceContext ..> VulkanGpuDevice : CreateBorrowedAsync
  VulkanBorrowedDeviceContext ..> HostRuntime : borrows handles and shared queue gate
  HostRuntime ..> VulkanBorrowedDeviceContext : supplies
```

This contract does not import OpenXR swapchain images, define external image layouts or semaphores, render either eye, or submit an OpenXR projection layer. Those remain separate integration work and must not be inferred from borrowed-device support.
