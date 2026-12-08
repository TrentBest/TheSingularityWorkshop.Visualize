# `src/GPU/GpuHostInfo.cs` — host/runtime profile

`GpuHostInfo` records OS description/version, process and OS architecture, runtime version, and process bitness. `CaptureCurrent()` reads .NET runtime/environment facts only; it does not load or probe a graphics API.

```mermaid
classDiagram
  class GpuHostInfo {
    string OperatingSystem
    string OperatingSystemVersion
    Architecture ProcessArchitecture
    Architecture OperatingSystemArchitecture
    string RuntimeVersion
    bool Is64BitProcess
    CaptureCurrent()
  }
  GpuSystemDetector --> GpuHostInfo : captures
```

The host profile contextualizes backend availability but is not a hardware inventory.
