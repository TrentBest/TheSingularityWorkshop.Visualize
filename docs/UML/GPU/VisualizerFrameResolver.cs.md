# `src/GPU/VisualizerFrameResolver.cs` — pre-submit command validation

`VisualizerFrameResolver.Resolve(frame, resources)` resolves each command in original order. It requires geometry and material, validates index ranges and effective base-vertex indices, and resolves/validates optional instance ranges. Missing resources and invalid ranges throw command-indexed diagnostics.

```mermaid
classDiagram
  class VisualizerFrameResolver {
    Resolve(frame,resources)
    ValidateIndexRange()
    MissingResource()
  }
  VisualizerFrameResolver ..> VisualizerFrame
  VisualizerFrameResolver ..> IVisualizerResourceProvider
  VisualizerFrameResolver ..> ResolvedVisualizerDrawCommand : returns ordered list
```

The resolver does not allocate GPU resources, upload bytes, cache native handles, or prove rendering.
