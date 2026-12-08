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
    -RendererVisualizerFrame(frame, sourceId, sourceRevision)
  }
  RendererVisualizerFrame --> VisualizerFrame
```

## Observed contract

- Construction is internal; `RendererFrameAdapter.AdaptWithProvenance` is the public creation path.
- Rejects a null frame, negative revision, whitespace source identifier, and a non-zero revision without a source identifier.
- A null source identifier with revision zero represents an unprovenanced frame.
- Exposes immutable frame, source identifier, source revision, and a derived provenance-presence flag.

## Dependencies and boundary

Depends only on Visualize's `VisualizerFrame`; the containing adapter assembly supplies the Renderer-specific provenance contract. Keeping this metadata outside Visualize core avoids a reverse dependency on Renderer.

## Evidence and constraints

The Renderer adapter proof and tests cover frame adaptation and source provenance. Provenance identifies the source snapshot; it is not a content hash, freshness guarantee, or resource-lifetime lease.

## Source

- `integrations/RendererAdapter/RendererVisualizerFrame.cs`
- `integrations/RendererAdapter/RendererFrameAdapter.cs`
