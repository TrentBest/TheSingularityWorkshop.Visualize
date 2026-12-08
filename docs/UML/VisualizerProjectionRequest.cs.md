# UML — `VisualizerProjectionRequest.cs`

**Source:** [`VisualizerProjectionRequest.cs`](../../VisualizerProjectionRequest.cs)

## Responsibility
Defines source-region and destination descriptions for a projection handoff.

## Types
- `VisualizerSourceRectangle`: finite origin, positive finite extent, and producer-defined coordinate-system label; right/bottom edges must remain finite.
- `VisualizerProjectionSpace`: Screen or World.
- `VisualizerProjectionTarget`: stable target ID, space, positive viewport dimensions, and finite source-to-destination matrix.
- `VisualizerProjectionRequest`: binds a valid source rectangle to a non-null target.

## Neighborhood
```mermaid
classDiagram
  VisualizerProjectionRequest *-- VisualizerSourceRectangle
  VisualizerProjectionRequest *-- VisualizerProjectionTarget
  VisualizerProjectionTarget --> VisualizerProjectionSpace
  VisualizerProjectionBatch o-- VisualizerProjectionRequest
```

## Evidence boundary
Matrix convention is defined by the host/adapter. This contract does not perform projection, GUI layout, surface ownership, or GPU work.