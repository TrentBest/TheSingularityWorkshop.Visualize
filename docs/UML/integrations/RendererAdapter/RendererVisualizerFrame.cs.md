# `integrations/RendererAdapter/RendererVisualizerFrame.cs` — source-backed UML

## Responsibility

Adapter-owned provenance sidecar that carries a backend-neutral Visualize frame alongside the Renderer source snapshot identity and revision that produced it.

## Class diagram

```mermaid
classDiagram
  class RendererVisualizerFrame {
    +VisualizerFrame Frame
    +string SourceId
    +long SourceRevision
    +bool HasSourceProvenance
    +string ObserverId
    +long ObserverRevision
    +bool HasObserverProvenance
    -RendererVisualizerFrame(frame, sourceId, sourceRevision, observerId, observerRevision)
  }
  RendererVisualizerFrame --> VisualizerFrame
```

## Observed contract

- Construction is internal; `RendererFrameAdapter.AdaptWithProvenance` is the public creation path.
- Rejects a null frame, negative source/observer revisions, whitespace identifiers, and non-zero revisions without their corresponding identifiers.
- Observer provenance requires source provenance; legacy source-only frames remain valid and explicitly observer-unprovenanced.
- A null source identifier with revision zero represents an unprovenanced frame.
- Exposes immutable frame, source identity/revision/token, optional observer identity/revision, and derived provenance-presence flags.
- Observer fields are correlation metadata only; they do not establish freshness, authority, completeness, or global acceptance.

## Dependencies and boundary

Depends only on Visualize's `VisualizerFrame`; the containing adapter assembly supplies the Renderer-specific provenance contract. Keeping this metadata outside Visualize core avoids a reverse dependency on Renderer.

## Evidence and constraints

The Renderer adapter tests cover source provenance with and without observer provenance. Provenance identifies the source and observer context; it is not a content hash, freshness guarantee, global acceptance decision, or resource-lifetime lease.

## Source

- `integrations/RendererAdapter/RendererVisualizerFrame.cs`
- `integrations/RendererAdapter/RendererFrameAdapter.cs`
