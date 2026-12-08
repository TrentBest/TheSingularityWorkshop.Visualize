# UML — `VisualizerResourceCatalog.cs`

**Source:** [`VisualizerResourceCatalog.cs`](../../VisualizerResourceCatalog.cs)

## Responsibility
Thread-safe bootstrap implementation of `IVisualizerResourceProvider` for geometry, material, and instance snapshots.

## Contract and behavior
- Separate dictionaries are keyed by `VisualizerResourceId`.
- Set methods reject invalid IDs and null resources, then replace the current entry under a lock.
- TryGet methods resolve under the same lock.
- Remove methods return whether an entry existed.
- The source explicitly characterizes this as a bootstrap utility, not the final streaming/residency system.

## Neighborhood
```mermaid
classDiagram
  IVisualizerResourceProvider <|.. VisualizerResourceCatalog
  VisualizerResourceCatalog o-- VisualizerGeometry
  VisualizerResourceCatalog o-- VisualizerMaterial
  VisualizerResourceCatalog o-- VisualizerInstanceBuffer
```

## Evidence boundary
The catalog synchronizes dictionary operations only. It does not define GPU residency, eviction, streaming, revision conflict policy, or atomic multi-resource snapshots.