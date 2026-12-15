# UML — `VisualizerRetainedImage.cs`

**Source:** [`VisualizerRetainedImage.cs`](../../VisualizerRetainedImage.cs)

## Responsibility

Defines retained-image identity, complete source/observer/content/extent provenance, ordered frame-composition references, and a CPU metadata reuse catalog.

## Contract and behavior

- `VisualizerImageId` uses zero as invalid.
- `VisualizerRetainedImageDescriptor` requires valid identity, nonzero source bucket, and positive extent; it records content, source, and observer revisions independently.
- Observer revision is an exact reuse key, not a reprojection guarantee.
- `VisualizerImageComposition` preserves image identity and back-to-front layer. Its legacy two-argument constructor leaves optional provenance fields at zero; the metadata-bearing constructor requires a source bucket and positive pixel extent and carries source bucket, content/source/observer revisions, and dimensions.
- `HasProvenance` detects whether any optional provenance field is populated. This intentionally includes partial metadata: the planner validates every supplied field rather than silently treating the reference as identity-only. Legacy identity/layer-only references leave every optional field at zero.
- `VisualizerImageFrameResourcePlanner` validates every supplied composition provenance field against the resolved retained-image payload descriptor before planning it; legacy references retain identity-only lookup semantics.
- `VisualizerRetainedImageCatalog` registers/removes descriptors and only reuses an entry when every descriptor field matches.

## Neighborhood

```mermaid
classDiagram
  VisualizerRetainedImageDescriptor --> VisualizerImageId
  VisualizerImageComposition --> VisualizerImageId
  VisualizerRetainedImageCatalog o-- VisualizerRetainedImageDescriptor
  VisualizerFrame o-- VisualizerImageComposition
  VisualizerImageFrameResourcePlanner ..> VisualizerImageComposition : validates provenance
  VisualizerImageFrameResourcePlanner ..> VisualizerRetainedImageDescriptor : compares
```

## Evidence boundary

The catalog stores metadata only; it owns no pixel payload, GPU resource, synchronization, or reprojection policy. Provenance validation is a CPU-side consistency check, not evidence of GPU residency or pixel composition.
