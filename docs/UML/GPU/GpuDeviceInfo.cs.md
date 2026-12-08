# `src/GPU/GpuDeviceInfo.cs` — selected-device summary

`GpuDeviceInfo` is a stable immutable summary of a selected device: name, backend, optional vendor/device IDs, optional dedicated-memory byte count, and a software-device flag.

```mermaid
classDiagram
  class GpuDeviceInfo {
    string Name
    string Backend
    uint? VendorId
    uint? DeviceId
    ulong? DedicatedMemoryBytes
    bool IsSoftware
  }
  IGpuDevice --> GpuDeviceInfo : Info
```

It is intentionally smaller than adapter inventory and does not expose API handles, queue objects, or unverified performance characteristics.
