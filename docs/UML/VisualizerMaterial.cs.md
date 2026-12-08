# UML — `VisualizerMaterial.cs`

**Source:** [`VisualizerMaterial.cs`](../../VisualizerMaterial.cs)

## Responsibility
Minimal immutable material input for the first backend prototype.

## Contract
- Stores caller-managed revision, linear-space base color, and double-sided flag.
- Constructor rejects non-finite color components.
- XML remarks explicitly state this is not a complete physically based material model.

## Neighborhood
```mermaid
classDiagram
  VisualizerMaterial --> Vector4 : BaseColor
  IVisualizerResourceProvider ..> VisualizerMaterial
  VisualizerDrawCommand ..> VisualizerMaterial : logical ID resolved by provider
```

## Evidence boundary
The record describes a narrow material input. It does not define shader graphs, textures, lighting, or a PBR pipeline.