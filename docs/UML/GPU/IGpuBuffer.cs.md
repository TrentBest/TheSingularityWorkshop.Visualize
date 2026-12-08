# `src/GPU/IGpuBuffer.cs` — opaque GPU allocation lifetime

`IGpuBuffer` is an asynchronously disposable allocation exposing only its original `GpuBufferDescriptor` and disposed state. Native handles remain private to adapters; disposal must respect in-flight submissions.

```mermaid
classDiagram
  class IGpuBuffer {
    GpuBufferDescriptor Descriptor
    bool IsDisposed
    DisposeAsync()
  }
  IGpuDevice --> IGpuBuffer : creates
  VulkanGpuBuffer ..|> IGpuBuffer
```

The abstraction intentionally avoids exposing Vulkan/D3D handles or imposing a windowing system.
