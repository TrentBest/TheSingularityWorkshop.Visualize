# `src/GPU/IGpuAdapterProvider.cs` — backend discovery seam

`IGpuAdapterProvider` exposes a stable backend identifier and asynchronous enumeration of all adapters visible to that API. Implementations live in optional backend packages, keeping the core GPU assembly free of vendor/API bindings.

```mermaid
classDiagram
  class IGpuAdapterProvider {
    string Backend
    EnumerateAdaptersAsync(cancellationToken)
  }
  GpuSystemDetector --> IGpuAdapterProvider : aggregates
  IGpuAdapterProvider ..> GpuAdapterInfo : returns
```

Enumeration is not device selection or logical-device creation.
