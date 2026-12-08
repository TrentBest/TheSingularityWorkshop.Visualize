# `src/GPU/GpuAdapterInfo.cs` — adapter inventory contract

`GpuAdapterType` classifies reported adapters as unknown, discrete, integrated, virtual, or software. `GpuAdapterInfo` is the backend-neutral immutable record for one enumerated adapter.

```mermaid
classDiagram
  class GpuAdapterType
  class GpuAdapterInfo {
    string AdapterId
    string Backend
    string Name
    GpuAdapterType Type
    uint? VendorId
    uint? DeviceId
    string? DriverVersion
    string? ApiVersion
    ulong? DedicatedMemoryBytes
    ulong? SharedMemoryBytes
    IReadOnlyList~string~ SupportedFeatures
    ulong? DeviceLocalMemoryBytes
    ulong? NonDeviceLocalMemoryBytes
  }
  GpuSystemDetector --> GpuAdapterInfo : aggregates
  IGpuAdapterProvider --> GpuAdapterInfo : enumerates
```

Unknown values remain unknown; consumers must not infer identity or capability from display names or vendor IDs. Heap totals and dedicated/shared memory fields are distinct reporting concepts. This record is inventory data, not proof of device initialization or workload support.
