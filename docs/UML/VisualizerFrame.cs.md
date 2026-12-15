# UML — `VisualizerFrame.cs`

**Source:** [`VisualizerFrame.cs`](../../VisualizerFrame.cs)

## Responsibility

Defines the backend-neutral presentation snapshot passed to Visualizer: observer/view transforms, ordered indexed draw commands, upstream representation labels, semantic entity/part identity, and ordered retained-image composition references.

## Class diagram

```mermaid
classDiagram
    class VisualizerFrame {
      +VisualizerView View
      +IReadOnlyList~VisualizerDrawCommand~ Commands
      +IReadOnlyList~VisualizerImageComposition~ ImageCompositions
    }
    class VisualizerView {
      <<record struct>>
      +Vector3 ObserverPosition
      +Matrix4x4 View
      +Matrix4x4 Projection
    }
    class VisualizerDrawCommand {
      <<record struct>>
      +VisualizerResourceId Geometry
      +VisualizerResourceId Material
      +Matrix4x4 WorldTransform
      +int IndexCount
      +int FirstIndex
      +int BaseVertex
      +VisualizerRepresentation Representation
      +VisualizerResourceId Instances
      +int InstanceCount
      +int FirstInstance
      +VisualizerEntityId Entity
      +VisualizerEntityPartId PartId
    }
    class VisualizerRepresentation {
      <<enumeration>>
      Semantic
      Aggregate
      Distant
      Near
      Interactive
    }
    class VisualizerEntityId {
      <<record struct>>
      +ulong Value
      +bool IsValid
      +Invalid
    }
    class VisualizerEntityPartId {
      <<record struct>>
      +ulong Value
      +bool IsValid
      +Invalid
    }
    class VisualizerImageComposition
    VisualizerFrame *-- VisualizerView
    VisualizerFrame o-- VisualizerDrawCommand
    VisualizerFrame o-- VisualizerImageComposition
    VisualizerDrawCommand --> VisualizerRepresentation
    VisualizerDrawCommand --> VisualizerEntityId
    VisualizerDrawCommand --> VisualizerEntityPartId
```

## Observed behavior

- The constructor snapshots command and image-composition sequences into array-backed read-only lists, preserving source order.
- Draw commands preserve optional stable part identity within a semantic entity; zero remains the unassigned sentinel.
- `VisualizerDrawCommand` rejects invalid geometry/material IDs, non-positive index/instance counts, negative range starts, and non-default instance ranges without a valid instance resource.
- Image compositions are required to carry a valid image identity and remain in back-to-front layer order.
- Representation values are copied from Renderer; this frame contract does not perform LOD or bucket selection.

## Boundaries and non-claims

This file defines data contracts only. It does not resolve resources, choose representations, schedule buckets, submit GPU work, or prove a presentation backend exists.
