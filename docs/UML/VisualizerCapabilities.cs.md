# UML — `VisualizerCapabilities.cs`

**Source:** [`VisualizerCapabilities.cs`](../../VisualizerCapabilities.cs)

## Responsibility
Immutable runtime report of a backend's declared capabilities and optional device limits.

## Contract
- Constructor requires nonblank backend/API names and nonnegative maximum texture dimension/buffer bytes.
- Reports compute, instancing, indirect drawing, and presentation-surface support as Boolean facts.
- A zero maximum dimension or buffer size means “not reported,” not “unlimited.”
- The record describes a backend snapshot; it does not implement or independently verify the features.

## Neighborhood
```mermaid
classDiagram
  class VisualizerCapabilities {
    <<record>>
    +BackendName string
    +ApiName string
    +SupportsCompute bool
    +SupportsInstancing bool
    +SupportsIndirectDrawing bool
    +SupportsPresentationSurface bool
    +MaximumTextureDimension int
    +MaximumBufferBytes int
  }
  IVisualizerBackend --> VisualizerCapabilities : Capabilities
  Visualizer --> VisualizerCapabilities : exposes
```

## Evidence boundary
Capability values must be corroborated by backend implementation and tests before being used as performance or production claims.