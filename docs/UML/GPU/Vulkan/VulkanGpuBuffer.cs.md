# `src/GPU/Vulkan/VulkanGpuBuffer.cs` — owned Vulkan buffer allocation

Internal `VulkanGpuBuffer` implements `IGpuBuffer` and retains its owning `VulkanGpuDevice`, native buffer and memory handles, descriptor, selected memory properties, allocation size, and disposed state. `DestroyNative` destroys the buffer before freeing memory; public async disposal delegates to the owner so the device lock governs lifetime.

```mermaid
classDiagram
  class VulkanGpuBuffer {
    GpuBufferDescriptor Descriptor
    bool IsDisposed
    DestroyNative(vk,device)
    DisposeAsync()
  }
  VulkanGpuBuffer ..|> IGpuBuffer
  VulkanGpuBuffer --> VulkanGpuDevice : owner
```

Native handles are internal. The owner must remain alive while resources are active; dedicated allocations are used rather than a memory suballocator.
