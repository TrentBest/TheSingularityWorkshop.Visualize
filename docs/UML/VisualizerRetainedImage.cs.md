# UML — `VisualizerRetainedImage.cs`

**Source:** [`VisualizerRetainedImage.cs`](../../VisualizerRetainedImage.cs)

## Responsibility
Defines retained-image identity, provenance descriptor, ordered frame-composition reference, and a CPU metadata reuse catalog.

## Contract and behavior
- `VisualizerImageId` uses zero as invalid.
- `VisualizerRetainedImageDescriptor` requires valid identity, nonzero source bucket, and positive extent; it records content/source/observer revisions.
- Observer revision is an exact reuse key, not a reprojection guarantee.
- `VisualizerImageComposition` associates an image with a back-to-front layer.
- `VisualizerRetainedImageCatalog` registers/removes descriptors and only reuses an entry when every descriptor field matches.

## Neighborhood
```mermaid
classDiagram
  VisualizerRetainedImageDescriptor --> VisualizerImageId
  VisualizerImageComposition --> VisualizerImageId
  VisualizerRetainedImageCatalog o-- VisualizerRetainedImageDescriptor
  VisualizerFrame o-- VisualizerImageComposition
```

## Evidence boundary
The catalog stores metadata only; it owns no pixel payload, GPU resource, synchronization, or reprojection policy.