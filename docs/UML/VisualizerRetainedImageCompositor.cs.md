# UML — `VisualizerRetainedImageCompositor.cs`

**Source:** [`VisualizerRetainedImageCompositor.cs`](../../VisualizerRetainedImageCompositor.cs)

## Responsibility

Composes already-projected retained-image layers into one deterministic CPU RGBA8 reference image. It owns the pixel-level source-over operation and coverage union, but not observer selection, cross-layer depth policy, refresh scheduling, GPU residency, or host presentation.

## Class diagram

```mermaid
classDiagram
    class VisualizerRetainedImageCompositionLayer {
      +VisualizerReprojectedImage Image
      +int Layer
    }
    class VisualizerRetainedImageCompositor {
      +Composite(layers) VisualizerCompositedRetainedImage
    }
    class VisualizerCompositedRetainedImage {
      +int Width
      +int Height
      +int RowPitchBytes
      +int CoveredPixelCount
      +bool IsComplete
      +IReadOnlyList~Descriptor~ Sources
      +GetRowBytes(row) ReadOnlySpan
      +CopyPixels() byte[]
      +IsCovered(x,y) bool
    }
    VisualizerRetainedImageCompositionLayer --> VisualizerReprojectedImage
    VisualizerRetainedImageCompositor ..> VisualizerRetainedImageCompositionLayer
    VisualizerRetainedImageCompositor ..> VisualizerCompositedRetainedImage
    VisualizerRetainedImageCompositor ..> VisualizerRetainedImageCoverage
```

## Composition contract

1. Inputs are already reprojected to the same target extent.
2. All source descriptors must carry the same observer revision.
3. Layers are ordered by ascending layer value; equal layers preserve caller order.
4. Each covered pixel is blended using source-over alpha. RGB is decoded from sRGB to linear light, blended with linear alpha, then encoded back to sRGB.
5. Output coverage is the union of input coverage, independent of alpha. An explicitly covered transparent pixel remains covered; a disoccluded pixel remains uncovered unless another layer supplies it.
6. Source descriptors are retained in exact composition order. The output pixel buffer is immutable to callers.

## Evidence and limits

`VisualizerRetainedImageCompositorTests` covers back-to-front ordering, transparent source preservation, linear-light alpha blending, stable equal-layer order, coverage union, extent/observer validation, empty input, and defensive output copying.

This is a CPU reference compositor over projected images. It does not establish GPU composition, cross-layer depth testing, physical-GPU performance, a persistent GPU bucket cache, Renderer frame-batch ingestion, or host presentation.
