# `src/GPU/GpuBufferUsage.cs` — API-neutral buffer flags

The `[Flags]` enum declares Vertex, Index, ShaderRead, ShaderWrite, TransferDestination, TransferSource, and Indirect capabilities. `None` is zero and is invalid for a concrete allocation descriptor.

```mermaid
classDiagram
  class GpuBufferUsage {
    None
    Vertex
    Index
    ShaderRead
    ShaderWrite
    TransferDestination
    TransferSource
    Indirect
  }
  GpuBufferUsage --> VulkanBufferUsageMapper : translated by
  GpuBufferDescriptor --> GpuBufferUsage
```

The enum is deliberately independent of native API flag values. Backend adapters must map every supported bit and reject unknown bits; declaring usage does not itself make a buffer resident or usable.
