# `integrations/RendererAdapter/RendererFrameSubmissionExporter.cs` — source-backed UML

## Responsibility

Exports a Renderer-selected immutable scene snapshot or adapted Renderer frame through Visualize's existing browser v1 submission envelope while retaining source and observer provenance.

## Class diagram

```mermaid
classDiagram
  class RendererFrameSubmissionExporter {
    <<static>>
    +ExportSnapshot(RenderSceneSnapshot, RenderView, observerId, observerRevision, IVisualizerResourceProvider, RendererFrameAdapter) string
    +Export(RendererVisualizerFrame, IVisualizerResourceProvider) string
  }
  class RendererFrameAdapter {
    +AdaptSnapshot(RenderSceneSnapshot, RenderView, observerId, observerRevision) RendererVisualizerFrame
  }
  class RendererVisualizerFrame
  class IVisualizerResourceProvider
  class VisualizerFrameSubmissionExporter {
    <<static>>
    +Export(VisualizerFrame, IVisualizerResourceProvider, VisualizerFrameProvenance) string
  }
  RendererFrameSubmissionExporter ..> RendererFrameAdapter : adapts snapshot
  RendererFrameSubmissionExporter ..> RendererVisualizerFrame : exports
  RendererFrameSubmissionExporter ..> IVisualizerResourceProvider : resolves referenced resources
  RendererFrameSubmissionExporter ..> VisualizerFrameSubmissionExporter : delegates v1 envelope
```

## Observed behavior

- `ExportSnapshot` accepts a source-owned immutable `RenderSceneSnapshot`, a host-provided `RenderView`, and explicit observer identity/revision.
- It uses the supplied adapter or creates the default adapter, calls `AdaptSnapshot`, then delegates to the provenance-aware `Export` overload.
- `Export` constructs `VisualizerFrameProvenance` from the adapter sidecar: source ID/revision/revision token, observer ID/revision, coordinate frame, and spatial unit.
- The existing Visualize exporter remains responsible for resource resolution, validation, and browser v1 JSON serialization. The integration helper does not duplicate the envelope schema.
- The caller supplies the `IVisualizerResourceProvider` for the adapted frame. Resource IDs must resolve in that provider; the helper does not invent or load resource payloads.

## Ownership boundary

Renderer and the authoritative host remain responsible for observer/representation evaluation and for constructing a snapshot from accepted decisions. The snapshot-to-frame adapter stamps the exact snapshot and host observer revisions; this exporter does not run `ObserverRepresentationPipeline`, select representations, infer revision coherence, or own browser/WebGPU lifecycle.

Visualize owns the backend-neutral frame and browser submission contract. The helper is an integration seam only; it does not add a dependency from Renderer to Visualize core or make Visualize core depend on Renderer.

## Evidence and constraints

- `tests/TheSingularityWorkshop.Visualize.Tests/RendererFrameAdapterTests.cs` verifies snapshot adaptation and browser envelope export with source, observer, entity, geometry, and material provenance.
- The observer-driven Renderer-to-Visualize proof remains a separate integration proof; a successful snapshot export alone is not evidence that the caller executed observer policy.
- Browser/WebGPU execution and pixel evidence are validated by the existing browser proof workflow, not by this serializer.

## Source

- `integrations/RendererAdapter/RendererFrameSubmissionExporter.cs`
- `integrations/RendererAdapter/RendererFrameAdapter.cs`
- `integrations/RendererAdapter/RendererVisualizerFrame.cs`
- `src/GPU/VisualizerFrameSubmissionExporter.cs`
