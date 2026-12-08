# `src/GPU/GpuBufferDescriptor.cs` — allocation declaration and range guards

`GpuBufferDescriptor` is a readonly value record describing byte size, `GpuBufferUsage`, and an optional diagnostic label. `Validate()` rejects zero size, empty usage, and unknown flag bits. `ValidateUploadRange` and `ValidateReadbackRange` use subtraction-based bounds checks to avoid unsigned overflow; readback additionally requires `TransferSource` and a managed-array-compatible length.

```mermaid
classDiagram
  class GpuBufferDescriptor {
    ulong SizeInBytes
    GpuBufferUsage Usage
    string Label
    Validate()
    ValidateUploadRange(offset,size)
    ValidateReadbackRange(offset,size)
  }
  GpuBufferDescriptor --> GpuBufferUsage
  IGpuDevice ..> GpuBufferDescriptor : validates/allocates
```

These are API-neutral validation rules. Native allocation and transfer completion belong to the selected `IGpuDevice` implementation.
