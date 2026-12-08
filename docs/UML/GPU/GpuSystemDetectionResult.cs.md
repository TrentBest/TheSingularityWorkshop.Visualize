# `src/GPU/GpuSystemDetectionResult.cs` — discovery snapshot and failure model

The file defines `GpuBackendDiscoveryFailure` (backend, exception type, message) and `GpuSystemDetectionResult` (host, timestamp, adapters, failures). `HasAdapters` reports whether any provider returned devices; `IsComplete` means no configured provider failed.

```mermaid
classDiagram
  class GpuBackendDiscoveryFailure
  class GpuSystemDetectionResult {
    GpuHostInfo Host
    DateTimeOffset DetectedAt
    IReadOnlyList~GpuAdapterInfo~ Adapters
    IReadOnlyList~GpuBackendDiscoveryFailure~ Failures
    HasAdapters
    IsComplete
  }
  GpuSystemDetectionResult --> GpuHostInfo
  GpuSystemDetectionResult --> GpuAdapterInfo
  GpuSystemDetectionResult --> GpuBackendDiscoveryFailure
```

A partial result preserves successful providers alongside failures. Completeness describes enumeration, not device creation or rendering.
