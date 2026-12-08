# UML — `SvgVisualizerBackend.cs`

**Source:** [`SvgVisualizerBackend.cs`](../../SvgVisualizerBackend.cs)

## Responsibility
Implements `IVisualizerBackend` as a deterministic CPU-side SVG artifact generator. It consumes triangle-list draw commands and logical geometry/material/instance snapshots, projects vertices using world-view-projection transforms, and sends SVG text to a caller-owned sink.

## Contract and behavior
- Constructor validates sink, background color, and positive output dimensions.
- `BuildSvg` returns serialized SVG without invoking the sink; `RenderAsync` builds and sends the artifact, then reports `WasPresented=false`.
- A lifecycle lock serializes builds, sink calls, and disposal.
- Missing resources, invalid index/instance ranges, unsupported non-triangle-list counts, invalid clip coordinates, and invalid alpha fail explicitly.
- Output is static SVG; this implementation is not a GPU renderer or interactive host surface.

## Neighborhood
```mermaid
classDiagram
  IVisualizerBackend <|.. SvgVisualizerBackend
  SvgVisualizerBackend ..> VisualizerFrame
  SvgVisualizerBackend ..> IVisualizerResourceProvider
  SvgVisualizerBackend ..> VisualizerSvgDocument : serializes
  SvgVisualizerBackend ..> VisualizerFrameResult : returns
```

## Evidence boundary
SVG output proves CPU projection and artifact serialization only. It does not prove GPU execution or host-surface presentation.