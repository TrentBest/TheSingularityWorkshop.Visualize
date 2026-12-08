# `src/GPU/Vulkan/VulkanGpuDevice.cs` — logical device, resource and offscreen operations

`VulkanGpuDevice` is the partial native implementation of `IGpuDevice`. It owns the Vulkan loader wrapper, instance, physical/logical device, selected queue, command pool, child buffers/images, and a synchronization lock. The factory selects an explicitly requested enumerated adapter and a queue family; graphics-only and graphics+compute creation paths have distinct capability requirements.

The implementation creates dedicated device buffers and offscreen color/depth images, performs staging uploads/readbacks, transitions image layouts, clears and reads back pixels, and destroys child resources before device teardown. Operations are serialized and fence-completed; this prioritizes correctness and simple lifetime semantics over throughput.

```mermaid
classDiagram
  class VulkanGpuDevice {
    QueueFamilyIndex
    SelectedQueueCapabilities
    SupportsCompute
    Info
    SelectOffscreenColorFormat()
    SelectOffscreenDepthFormat()
    CreateOffscreenColorImageAsync()
    TransitionOffscreenImageAsync()
    ClearOffscreenImageAsync()
    ReadbackOffscreenImageAsync()
    DisposeAsync()
  }
  VulkanGpuDevice ..|> IGpuDevice
  VulkanGpuDevice o-- VulkanGpuBuffer
  VulkanGpuDevice o-- VulkanOffscreenImage
  VulkanGpuDevice ..> VulkanQueueFamilySelector
  VulkanGpuDevice ..> VulkanMemoryTypeSelector
  VulkanGpuDevice ..> VulkanOffscreenColorFormatSelector
  VulkanGpuDevice ..> VulkanOffscreenDepthFormatSelector
  VulkanGpuDevice ..> VulkanGpuDevice.Rendering
```

The rendering partial is documented separately. A logical device or offscreen image is not, by itself, evidence of host presentation or physical-GPU performance.
