# UML — `VisualizerGeometry.cs`

**Source:** [`VisualizerGeometry.cs`](../../VisualizerGeometry.cs)

## Responsibility
Immutable CPU-side indexed geometry snapshot in the initial Visualize vertex layout.

## Contract and behavior
- Constructor defensively copies vertices and 32-bit indices.
- Requires at least one vertex and index; every vertex position, normal, UV, and color component must be finite.
- Every index must address an existing vertex.
- Exposes read-only collections and contiguous `ReadOnlyMemory` views backed by the same private snapshots.
- `Revision` is caller-managed and intended for backend cache invalidation.

## Neighborhood
```mermaid
classDiagram
  class VisualizerGeometry {
    +Revision ulong
    +Vertices IReadOnlyList~VisualizerVertex~
    +Indices IReadOnlyList~uint~
    +VertexMemory ReadOnlyMemory
    +IndexMemory ReadOnlyMemory
  }
  VisualizerGeometry *-- VisualizerVertex
  IVisualizerResourceProvider ..> VisualizerGeometry
  VisualizerFrame ..> VisualizerGeometry : resolves by ID
```

## Evidence boundary
This is a compact CPU description, not a complete vertex-layout system or a native GPU buffer. The one-layout limitation is explicit in source remarks.