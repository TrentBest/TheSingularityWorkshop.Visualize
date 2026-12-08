# UML — `IVisualizerFrameAdapter.cs`

**Source:** [`IVisualizerFrameAdapter.cs`](../../IVisualizerFrameAdapter.cs)

## Responsibility
Defines the generic seam from a renderer-owned frame model into Visualize's backend-neutral `VisualizerFrame`. The contravariant source type allows adapters to consume a source-frame type without coupling Visualize's core contract to a concrete Renderer package version.

## Contract
- `IVisualizerFrameAdapter<in TSourceFrame>.Adapt(TSourceFrame)` returns one `VisualizerFrame`.
- The XML contract requires preserving command order, transforms, logical resource identity, index ranges, and the upstream representation decision.
- The interface performs no conversion itself and owns no source frame, resources, or backend.

## Neighborhood
```mermaid
classDiagram
  class IVisualizerFrameAdapter~TSourceFrame~ {
    <<interface>>
    +Adapt(sourceFrame) VisualizerFrame
  }
  IVisualizerFrameAdapter ..> VisualizerFrame : produces
  Visualizer ..> IVisualizerFrameAdapter : invokes
```

## Evidence boundary
Correctness depends on concrete adapters and their tests; this interface alone does not prove a particular source mapping.