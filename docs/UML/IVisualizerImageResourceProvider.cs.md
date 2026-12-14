# UML — `IVisualizerImageResourceProvider.cs`

**Source:** [`IVisualizerImageResourceProvider.cs`](../../IVisualizerImageResourceProvider.cs)

## Responsibility
Resolves stable retained-image identities to immutable CPU pixel payloads. It is separate from geometry/material resource lookup and deliberately exposes no native GPU handles.

## Contract
- `IVisualizerImageResourceProvider.TryGetImage(...)` resolves one current immutable CPU payload.
- `IVisualizerImageFrameSnapshotProvider.GetImageSnapshot(...)` captures all requested image identities under one synchronization boundary; missing identities are omitted for the planner to report.
- `VisualizerRetainedImagePayloadStore` implements the snapshot interface and holds its update lock for the complete multi-image capture.
- The snapshot is CPU-side only; it does not upload, synchronize GPU work, or present pixels.

## Neighborhood
```mermaid
classDiagram
  class IVisualizerImageResourceProvider {
    <<interface>>
    +TryGetImage(id, image) bool
  }
  class IVisualizerImageFrameSnapshotProvider {
    <<interface>>
    +GetImageSnapshot(images) IReadOnlyDictionary
  }
  IVisualizerImageFrameSnapshotProvider --|> IVisualizerImageResourceProvider
  VisualizerRetainedImagePayloadStore ..|> IVisualizerImageFrameSnapshotProvider
  IVisualizerImageResourceProvider ..> VisualizerImageId
  IVisualizerImageResourceProvider ..> VisualizerRetainedImagePayload
  VisualizerImageFrameResourcePlanner ..> IVisualizerImageFrameSnapshotProvider
```

## Evidence boundary
The contract is intentionally narrower than a GPU texture provider. Device allocation, synchronization, and presentation belong to a concrete backend/host.