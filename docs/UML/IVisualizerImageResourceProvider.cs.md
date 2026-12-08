# UML — `IVisualizerImageResourceProvider.cs`

**Source:** [`IVisualizerImageResourceProvider.cs`](../../IVisualizerImageResourceProvider.cs)

## Responsibility
Resolves stable retained-image identities to immutable CPU pixel payloads. It is separate from geometry/material resource lookup and deliberately exposes no native GPU handles.

## Contract
- `TryGetImage(VisualizerImageId, out VisualizerRetainedImagePayload?)` reports whether the current payload is available.
- The payload is a CPU-side immutable snapshot; resolving it does not upload or present pixels.

## Neighborhood
```mermaid
classDiagram
  class IVisualizerImageResourceProvider {
    <<interface>>
    +TryGetImage(id, image) bool
  }
  IVisualizerImageResourceProvider ..> VisualizerImageId
  IVisualizerImageResourceProvider ..> VisualizerRetainedImagePayload
  VisualizerImageFrameResourcePlanner ..> IVisualizerImageResourceProvider
```

## Evidence boundary
The contract is intentionally narrower than a GPU texture provider. Device allocation, synchronization, and presentation belong to a concrete backend/host.