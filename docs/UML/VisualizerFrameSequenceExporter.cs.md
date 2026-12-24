# VisualizerFrameSequenceExporter

**Source:** `VisualizerFrameSequenceExporter.cs`  
**Namespace:** `TheSingularityWorkshop.Visualize`

## Type relationships

```mermaid
classDiagram
    class VisualizerFrameSequenceExporter {
        +Export(sequenceId, inputs, width, height, background, cancellationToken) VisualizerFrameSequenceArtifact
    }
    class VisualizerFrameSequenceInput {
        +FrameIndex
        +Frame
        +Resources
        +SourceSceneId
        +SourceSessionId
        +SourceRevision
        +PresentationTimestampTicks
        +DurationTicks
        +RendererRevision
    }
    class VisualizerFrameSequenceArtifact {
        +SequenceId
        +Representation
        +Width
        +Height
        +Frames
        +ManifestJson
        +UnsignedManifestBytes
        +SequenceSha256
    }
    class SvgVisualizerBackend
    class IVisualizerResourceProvider
    VisualizerFrameSequenceExporter --> VisualizerFrameSequenceInput
    VisualizerFrameSequenceExporter --> VisualizerFrameSequenceArtifact
    VisualizerFrameSequenceExporter --> SvgVisualizerBackend
    VisualizerFrameSequenceInput --> IVisualizerResourceProvider
```

## Responsibilities

- Accept only explicitly supplied frame snapshots and their resource providers.
- Require contiguous, ordered frame indices and non-overlapping presentation intervals.
- Require one scene, session, source revision, and renderer revision across the sequence.
- Render each frame with the existing CPU-side `SvgVisualizerBackend.BuildSvg` implementation.
- Emit UTF-8 SVG frame bytes, per-frame SHA-256 digests, a stable versioned JSON manifest, and a sequence digest over the unsigned manifest plus length-framed ordered frame bytes.
- Return a finalized artifact only after every frame succeeds; cancellation and rendering/resource errors propagate.

## Public contract

`VisualizerFrameSequenceInput` carries frame index, immutable `VisualizerFrame`, resource provider, scene/session/source revision, presentation timestamp and duration in .NET ticks, and renderer revision.

`VisualizerFrameSequenceArtifact` carries the output frames, signed manifest, exact defensive-copy `UnsignedManifestBytes` used as the digest prefix, and digest. CreatorNetwork can independently recompute the sequence digest without attempting to reconstruct or reserialize the producer's JSON. The representation is explicitly `frame-sequence/animatic-not-video`; each frame media type is `image/svg+xml`.

## Dependencies and constraints

- Uses `SvgVisualizerBackend` and `IVisualizerResourceProvider`; it does not duplicate the renderer or resource model.
- SVG backend capability metadata is preserved in the manifest. It reports CPU/SVG, not physical GPU execution.
- No desktop, browser-tab, viewport, microphone, or other ambient capture occurs.
- No MP4/WebM encoder, CreatorNetwork upload, credential handling, or publication is implemented.
- The sequence digest uses SHA-256 and a four-byte little-endian length prefix before each ordered frame payload, preventing ambiguous concatenation.
- This is a first producer slice; a Pages artifact proof and a CreatorNetwork exact-byte consumer handoff remain separate work.
