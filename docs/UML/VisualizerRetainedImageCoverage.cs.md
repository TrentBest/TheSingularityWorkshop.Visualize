# UML — `VisualizerRetainedImageCoverage.cs`

**Source:** [`VisualizerRetainedImageCoverage.cs`](../../VisualizerRetainedImageCoverage.cs)

## Responsibility
CPU reference model for mapping retained-image samples carrying world-space positions into a target view, explicitly tracking holes.

## Contract and behavior
- `VisualizerWorldCoverageSample` records coverage plus a world position.
- Constructor requires a row-major sample for every source pixel and finite coordinates for covered samples.
- `Reproject` applies row-vector `world * view * projection`, clips invalid/out-of-frustum points, maps to target pixels, and keeps the nearest sample under the documented 0..1 depth convention.
- `VisualizerReprojectedCoverage` exposes covered-pixel count, completeness, source-index lookup, and depth lookup with coordinate bounds checks.

## Neighborhood
```mermaid
classDiagram
  VisualizerRetainedImageCoverage *-- VisualizerWorldCoverageSample
  VisualizerRetainedImageCoverage ..> VisualizerReprojectedCoverage : creates
  VisualizerReprojectedCoverage : CoveredPixelCount
  VisualizerReprojectedCoverage : IsComplete
```

## Evidence boundary
This is CPU coverage/reference logic, not color reprojection, a depth buffer, hole filling, temporal reconstruction, or proof of GPU acceleration.