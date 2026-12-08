# `src/GPU/IGpuDevice.cs` — explicit resource and transfer contract

`IGpuDevice` exposes selected-device information, asynchronous buffer creation, bounded contiguous uploads, and readback into a caller-owned managed byte array. Implementations validate descriptors, ownership, usage and ranges, and must keep submitted resources alive until native work is safe to reclaim. Cancellation before submission may abort; after submission synchronization must complete before cancellation is surfaced.

```mermaid
classDiagram
  class IGpuDevice {
    GpuDeviceInfo Info
    CreateBufferAsync(descriptor,token)
    UploadAsync(destination,source,offset,token)
    ReadbackAsync(source,size,offset,token)
    DisposeAsync()
  }
  IGpuDevice --> IGpuBuffer
  IGpuDevice --> GpuBufferDescriptor
  IGpuDevice --> GpuDeviceInfo
  VulkanGpuDevice ..|> IGpuDevice
```

No API-specific handles, surface/presenter, queue scheduling strategy, or benchmark API is part of this first contract.
