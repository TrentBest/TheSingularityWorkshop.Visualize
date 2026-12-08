# `src/GPU/ResolvedVisualizerDrawCommand.cs` — immutable resolved draw

This record pairs one `VisualizerDrawCommand` with its resolved immutable geometry and material snapshots and optional instance snapshot. It is the CPU validation result consumed by workload encoding; it is not a native allocation or cache entry.

```mermaid
classDiagram
  class ResolvedVisualizerDrawCommand
  ResolvedVisualizerDrawCommand --> VisualizerDrawCommand
  ResolvedVisualizerDrawCommand --> VisualizerGeometry
  ResolvedVisualizerDrawCommand --> VisualizerMaterial
  ResolvedVisualizerDrawCommand --> VisualizerInstanceBuffer
  VisualizerFrameResolver ..> ResolvedVisualizerDrawCommand : produces
  VisualizerWorkloadEncoder ..> ResolvedVisualizerDrawCommand : consumes
```
