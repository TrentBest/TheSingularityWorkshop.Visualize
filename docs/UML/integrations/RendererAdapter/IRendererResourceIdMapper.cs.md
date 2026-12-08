# `integrations/RendererAdapter/IRendererResourceIdMapper.cs` — source-backed UML

## Responsibility

Defines the explicit resource-identity translation seam between Renderer and Visualize. IDs are logical names, not content, resource ownership, or native handles.

## Class diagram

```mermaid
classDiagram
  class IRendererResourceIdMapper {
    <<interface>>
    +Map(RenderResourceId) VisualizerResourceId
  }
  class IdentityRendererResourceIdMapper {
    +Map(RenderResourceId) VisualizerResourceId
  }
  IRendererResourceIdMapper <|.. IdentityRendererResourceIdMapper
```

## Observed contract

- `Map` accepts a Renderer resource ID and returns the corresponding Visualize resource ID.
- `IdentityRendererResourceIdMapper` rejects invalid source IDs and preserves only the numeric value.
- Identity mapping is appropriate only when the host intentionally shares ID allocation. It does not prove that either catalog contains the resource or that IDs refer to equivalent content.
- Hosts with independent resource namespaces must provide a real mapper.

## Dependencies and boundary

References public resource-ID types from Renderer and Visualize. This adapter seam prevents either core package from depending on the other.

## Evidence and constraints

Renderer adapter tests and the Renderer-selected-frame proof exercise resource mapping. Mapping success is not resource-resolution success; the Visualize resource provider remains responsible for resolving actual geometry, material, and instance data.

## Source

- `integrations/RendererAdapter/IRendererResourceIdMapper.cs`
- `integrations/RendererAdapter/RendererFrameAdapter.cs`
