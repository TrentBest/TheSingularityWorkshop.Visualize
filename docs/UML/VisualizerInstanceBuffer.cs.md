# UML — `VisualizerInstanceBuffer.cs`

**Source:** [`VisualizerInstanceBuffer.cs`](../../VisualizerInstanceBuffer.cs)

## Responsibility
Immutable contiguous per-instance transform/tint snapshot for indexed instanced draws.

## Contract
- `VisualizerInstance` carries a world transform and color tint.
- Constructor defensively copies a non-empty input list and validates every transform and color component as finite.
- Exposes read-only collection and memory views over the same private snapshot.
- Caller-managed `Revision` supports backend cache invalidation.
- Instance data is presentation state, not authoritative world state.

## Neighborhood
```mermaid
classDiagram
  class VisualizerInstanceBuffer {
    +Revision ulong
    +Instances IReadOnlyList~VisualizerInstance~
    +InstanceMemory ReadOnlyMemory
  }
  class VisualizerInstance {
    <<record struct>>
    +WorldTransform Matrix4x4
    +Color Vector4
  }
  VisualizerInstanceBuffer *-- VisualizerInstance
  IVisualizerResourceProvider ..> VisualizerInstanceBuffer
  VisualizerDrawCommand --> VisualizerInstanceBuffer : optional resource
```

## Evidence boundary
The type stores CPU snapshots; actual instancing support is backend-specific and must be read from verified capabilities and execution evidence.