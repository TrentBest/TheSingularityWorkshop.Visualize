# UML — `VisualizerRetainedImageReprojector.cs`

**Source:** [`VisualizerRetainedImageReprojector.cs`](../../VisualizerRetainedImageReprojector.cs)

## Responsibility

Performs a CPU reference reprojection of an immutable retained RGBA8 image. It uses the source image's world-space coverage grid to map target pixels back to source pixels, respects nearest-depth selection when multiple source samples overlap, and leaves disoccluded/uncovered target pixels transparent.

This turns the existing coverage map into actual pixel output. It is still a CPU reference operation: it does not allocate GPU resources, upload pixels, synchronize devices, or present a frame.

## Class diagram

```mermaid
classDiagram
    class VisualizerRetainedImageReprojector {
      +Reproject(source, coverage, targetView, targetProjection, targetWidth, targetHeight) VisualizerReprojectedImage
    }
    class VisualizerReprojectedImage {
      +VisualizerRetainedImageDescriptor SourceDescriptor
      +int Width
      +int Height
      +int RowPitchBytes
      +VisualizerReprojectedCoverage Coverage
      +int CoveredPixelCount
      +bool IsComplete
      +GetRowBytes(row) ReadOnlySpan
      +CopyPixels() byte[]
    }
    class VisualizerRetainedImagePayload
    class VisualizerRetainedImageCoverage
    class VisualizerReprojectedCoverage
    VisualizerRetainedImageReprojector ..> VisualizerRetainedImagePayload : reads immutable pixels
    VisualizerRetainedImageReprojector ..> VisualizerRetainedImageCoverage : projects coverage
    VisualizerRetainedImageReprojector ..> VisualizerReprojectedCoverage : consumes mapping
    VisualizerRetainedImageReprojector ..> VisualizerReprojectedImage : creates
    VisualizerReprojectedImage --> VisualizerRetainedImageDescriptor : source provenance
    VisualizerReprojectedImage --> VisualizerReprojectedCoverage : target coverage
```

## Contract

1. Source payload and coverage extents must match exactly.
2. The existing coverage projector validates target dimensions and finite view/projection matrices, clips samples outside the normalized view/depth range, and resolves overlapping target samples to the nearest normalized depth.
3. Each covered target pixel copies the RGBA8 value from its selected source pixel. Source row pitch is respected, including padding.
4. Uncovered target pixels remain transparent RGBA (zero bytes); the result exposes the coverage map and completeness count rather than disguising holes.
5. The source payload is never mutated. The result owns a tightly packed defensive pixel copy and retains the original source descriptor as provenance.

## Evidence

`VisualizerRetainedImageReprojectorTests.cs` covers identity-view pixel preservation, disocclusion holes, nearest-depth pixel selection, padded source rows, source immutability, and source/coverage extent mismatch.

This is a deterministic CPU correctness reference, not a GPU compositor, temporal reprojection benchmark, physical-GPU proof, or complete bucket-frame integration. A future compositor must still combine this result with the authoritative Renderer batch and the frame's current/stale/missing bucket state.
