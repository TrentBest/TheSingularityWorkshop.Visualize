# UML — `VisualizerSceneSnapshot.cs`

**Source:** [`VisualizerSceneSnapshot.cs`](../../VisualizerSceneSnapshot.cs)

## Responsibility
Represents a complete immutable world-scene revision independently of any observer view and builds observer-specific `VisualizerFrame` snapshots.

## Contract and behavior
- Requires nonblank scene identity, nonzero revision, non-null objects, and unique entity IDs.
- Sorts objects deterministically by layer then entity identity.
- `CreateFrame` filters invisible objects and optional visible layers, concatenating their manifestation commands without mutating the scene.
- `VisualizerSceneObject` requires valid entity identity, nonnegative layer, nonempty commands, and matching entity identity on every command.

## Neighborhood
```mermaid
classDiagram
  VisualizerSceneSnapshot *-- VisualizerSceneObject
  VisualizerSceneObject o-- VisualizerDrawCommand
  VisualizerSceneSnapshot ..> VisualizerFrame : CreateFrame
  VisualizerSceneObject --> VisualizerEntityId
```

## Evidence boundary
Snapshots are complete replacements; this file does not define incremental patches, deletion messages, persistence, or cross-process replication.