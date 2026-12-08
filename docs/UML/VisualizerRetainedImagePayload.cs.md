# UML — `VisualizerRetainedImagePayload.cs`

**Source:** [`VisualizerRetainedImagePayload.cs`](../../VisualizerRetainedImagePayload.cs)

## Responsibility
Defines validated immutable CPU pixel payloads, image rectangles, and a synchronized copy-on-write payload store.

## Contract and behavior
- Supported format is currently `Rgba8Srgb` (four bytes per pixel); row pitch may include padding.
- Payload construction validates active row width and exact row-pitch × height byte length, then defensively copies bytes.
- `GetRowBytes` excludes padding; `CopyPixels` returns a defensive full-storage copy.
- Store `Set` requires a strictly newer content revision.
- `TryApplyPatch` requires matching base revision, stable identity/extent/source bucket, same format, contained dirty rectangle, valid patch pitch/length, and an advanced revision. It copies current storage and applies active patch bytes under the store lock.
- `TryGetImage` implements `IVisualizerImageResourceProvider`.

## Neighborhood
```mermaid
classDiagram
  IVisualizerImageResourceProvider <|.. VisualizerRetainedImagePayloadStore
  VisualizerRetainedImagePayloadStore o-- VisualizerRetainedImagePayload
  VisualizerRetainedImagePayload --> VisualizerRetainedImageDescriptor
  VisualizerRetainedImagePayload --> VisualizerImagePixelFormat
  VisualizerRetainedImagePayloadStore ..> VisualizerImageRectangle : patch region
```

## Evidence boundary
The store owns CPU bytes only. It does not upload textures, synchronize with a GPU, or provide an atomic multi-image frame snapshot.