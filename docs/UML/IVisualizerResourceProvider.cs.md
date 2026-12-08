# UML — `IVisualizerResourceProvider.cs`

**Source:** [`IVisualizerResourceProvider.cs`](../../IVisualizerResourceProvider.cs)

## Responsibility
Provides backend-neutral lookup for geometry, material, and optional contiguous instance snapshots by logical `VisualizerResourceId`.

## Contract
- `TryGetGeometry`, `TryGetMaterial`, and `TryGetInstances` each return a nullable resource through an out parameter and a Boolean presence result.
- The interface exposes descriptions, not native handles.
- Visualizer validates command references against this provider before backend submission.

## Neighborhood
```mermaid
classDiagram
  class IVisualizerResourceProvider {
    <<interface>>
    +TryGetGeometry(id, geometry) bool
    +TryGetMaterial(id, material) bool
    +TryGetInstances(id, instances) bool
  }
  Visualizer --> IVisualizerResourceProvider
  IVisualizerResourceProvider ..> VisualizerGeometry
  IVisualizerResourceProvider ..> VisualizerMaterial
  IVisualizerResourceProvider ..> VisualizerInstanceBuffer
```

## Evidence boundary
A provider's lookup success is not proof of native resource residency or GPU upload.