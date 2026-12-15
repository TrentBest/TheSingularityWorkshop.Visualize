# `integrations/RendererAdapter/IRendererImageIdMapper.cs` — source-backed UML

## Responsibility

Defines the independent identity-mapping boundary for retained images crossing from Renderer into Visualize. Image IDs are a separate namespace from geometry, material, and instance resource IDs.

## Class diagram

```mermaid
classDiagram
  class IRendererImageIdMapper {
    <<interface>>
    +Map(RenderImageId) VisualizerImageId
  }
  class IdentityRendererImageIdMapper {
    +Map(RenderImageId) VisualizerImageId
  }
  IRendererImageIdMapper <|.. IdentityRendererImageIdMapper
```

## Observed behavior

- `Map` accepts a valid Renderer `RenderImageId` and returns a Visualize `VisualizerImageId`.
- The identity mapper preserves the numeric value only as an explicit host convention; it does not prove that the two systems share image storage or payload ownership.
- Invalid source IDs are rejected. `RendererFrameAdapter` separately rejects a custom mapper that returns an invalid Visualize identity.
- Hosts can provide an independent mapper when their retained-image allocation namespaces differ.

## Ownership and boundaries

Renderer owns the source image identity and composition provenance. Visualize owns its image identity and payload lookup. The adapter maps identifiers only; it does not copy pixels, allocate GPU resources, or infer content equivalence.

## Source and tests

- `integrations/RendererAdapter/IRendererImageIdMapper.cs`
- `integrations/RendererAdapter/RendererFrameAdapter.cs`
- `tests/TheSingularityWorkshop.Visualize.Tests/RendererFrameAdapterTests.cs`
