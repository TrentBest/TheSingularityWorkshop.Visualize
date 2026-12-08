# UML — `VisualizerSvgDocument.cs`

**Source:** [`VisualizerSvgDocument.cs`](../../VisualizerSvgDocument.cs)

## Responsibility
Defines a small deterministic SVG document and a closed set of Visualize-owned drawing primitives, independent of GUI packages.

## Contract and behavior
- Validates finite positive viewport dimensions, background fill, optional role, unique primitive IDs, and each primitive's values.
- Snapshots supported primitive types (rectangle, circle, text, polygon) and copies attribute dictionaries.
- Serialization uses `XmlWriter`, invariant numeric formatting, stable attribute ordering, and XML text escaping.
- The primitive base class allow-lists only `fill-opacity`, `data-representation`, and `data-entity-id`; concrete types validate geometry/text fields.
- Unsupported primitive subclasses fail explicitly.

## Neighborhood
```mermaid
classDiagram
  VisualizerSvgDocument *-- VisualizerSvgPrimitive
  VisualizerSvgPrimitive <|-- VisualizerSvgRectangle
  VisualizerSvgPrimitive <|-- VisualizerSvgCircle
  VisualizerSvgPrimitive <|-- VisualizerSvgText
  VisualizerSvgPrimitive <|-- VisualizerSvgPolygon
  SvgVisualizerBackend ..> VisualizerSvgDocument : serializes
```

## Evidence boundary
This is a narrow SVG serialization model, not a GUI widget tree, browser runtime, general-purpose SVG DOM, or GPU presentation surface.