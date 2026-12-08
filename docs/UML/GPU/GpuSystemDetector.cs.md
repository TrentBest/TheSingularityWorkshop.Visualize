# `src/GPU/GpuSystemDetector.cs` — multi-provider discovery coordinator

The detector snapshots the supplied `IGpuAdapterProvider` collection, rejects null providers and blank backend identifiers, and enumerates providers sequentially. It validates returned adapter ownership/identity fields, preserves successful results, and captures ordinary provider exceptions as `GpuBackendDiscoveryFailure`. Caller-requested cancellation is rethrown.

```mermaid
classDiagram
  class GpuSystemDetector {
    IReadOnlyList~IGpuAdapterProvider~ _providers
    DetectAsync(cancellationToken)
    DetectAsync(host,cancellationToken)
  }
  GpuSystemDetector --> IGpuAdapterProvider
  GpuSystemDetector --> GpuSystemDetectionResult
  GpuSystemDetector ..> GpuHostInfo : CaptureCurrent
```

Discovery deliberately stops short of selecting or initializing a device, validating workload support, benchmarking, or presenting pixels.
