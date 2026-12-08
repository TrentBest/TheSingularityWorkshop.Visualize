# `src/GPU/Vulkan/VulkanAdapterProvider.cs` — Vulkan physical-device inventory

The optional Silk.NET.Vulkan provider creates a temporary Vulkan 1.0 instance, enumerates every exposed physical device, and reports device identity/type, raw IDs and driver bits, API version, queue-family graphics/compute/transfer availability, and device-local/non-device-local heap totals. It destroys the temporary instance and loader wrapper in a finally path.

```mermaid
classDiagram
  class VulkanAdapterProvider {
    Backend
    EnumerateAdaptersAsync(token)
    ReadQueueFeatures()
    ReadHeapSizes()
    MapDeviceType()
  }
  VulkanAdapterProvider ..|> IGpuAdapterProvider
  VulkanAdapterProvider ..> GpuAdapterInfo
```

This is inventory only: no logical device, selected adapter, workload, surface, pixel output, or benchmark is created here.
