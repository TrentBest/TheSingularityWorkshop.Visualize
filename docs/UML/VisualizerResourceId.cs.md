# UML — `VisualizerResourceId.cs`

**Source:** [`VisualizerResourceId.cs`](../../VisualizerResourceId.cs)

## Responsibility
Value identity for a logical Visualizer resource without exposing a native graphics handle.

## Contract
- Readonly record struct containing an unsigned 64-bit `Value`.
- `IsValid` is false only for the default zero value.
- Provider and draw-command contracts use this identity to refer to geometry, material, and instance data.

## Neighborhood
```mermaid
classDiagram
  class VisualizerResourceId {
    <<record struct>>
    +Value ulong
    +IsValid bool
  }
  VisualizerDrawCommand --> VisualizerResourceId
  IVisualizerResourceProvider --> VisualizerResourceId
```

## Evidence boundary
This is a logical key, not a GPU descriptor, pointer, allocation token, or globally coordinated resource registry.