# `integrations/RendererAdapter/RendererFrameAdapter.cs` — source-backed UML

## Responsibility

Adapts a Renderer `RenderFrame` into Visualize's backend-neutral `VisualizerFrame`, preserving command order and rendering semantics while translating resource identities at the integration boundary.

## Class diagram

```mermaid
classDiagram
  class IVisualizerFrameAdapter~T~
  class RendererFrameAdapter {
    -IRendererResourceIdMapper resourceIdMapper
    +RendererFrameAdapter()
    +RendererFrameAdapter(mapper)
    +Adapt(RenderFrame) VisualizerFrame
    +AdaptWithProvenance(RenderFrame) RendererVisualizerFrame
    -MapResource(RenderResourceId, role) VisualizerResourceId
    -MapRepresentation(RendererRepresentation) VisualizerRepresentation
  }
  class IRendererResourceIdMapper
  class RendererVisualizerFrame
  IVisualizerFrameAdapter <|.. RendererFrameAdapter
  RendererFrameAdapter --> IRendererResourceIdMapper
  RendererFrameAdapter --> RendererVisualizerFrame
```

## Observed mapping

- Copies observer position, view matrix, and projection matrix into the Visualize view.
- Preserves source command order, world transforms, index count/offset, base vertex, instance count/first instance, entity identity, and representation.
- Maps geometry, material, and optional instance resource IDs through the configured mapper and rejects invalid mapped IDs.
- Maps all five known representation values explicitly; unknown values throw instead of being coerced.
- `AdaptWithProvenance` returns the adapted frame with Renderer source identifier and revision in a sidecar object.

## Dependencies and ownership

Depends on Renderer source contracts and Visualize frame contracts. Renderer retains observer-relative representation and upstream frame decisions. Visualize receives a neutral frame and owns resource resolution/backend execution. The adapter does not select representations, mutate the source frame, or transfer resource ownership.

## Evidence and constraints

`RendererFrameAdapterTests` and the Renderer-selected-frame proof validate preservation. The default identity mapper is a convenience convention, not evidence that independent resource catalogs share content. Backend proof output is separately bounded by the backend actually used.

## Source

- `integrations/RendererAdapter/RendererFrameAdapter.cs`
- `integrations/RendererAdapter/IRendererResourceIdMapper.cs`
- `integrations/RendererAdapter/Proof/Program.cs`
