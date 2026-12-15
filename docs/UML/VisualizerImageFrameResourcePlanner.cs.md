# UML — `VisualizerImageFrameResourcePlanner.cs`

**Source:** [`VisualizerImageFrameResourcePlanner.cs`](../../VisualizerImageFrameResourcePlanner.cs)

## Responsibility

Builds a CPU-side frame resource plan for retained-image compositions by resolving each distinct image identity once and preserving the original composition order.

## Contract and behavior

- `Plan` rejects null frame/provider inputs.
- Snapshot-capable providers are asked for all distinct image identities in one batch; legacy providers retain per-image lookup semantics.
- First use of an image identity resolves its immutable payload and verifies that the payload descriptor identity matches the requested identity.
- When a composition carries full provenance, the planner compares source bucket, content/source/observer revisions, and pixel extent against the resolved payload descriptor.
- Provenance is checked for every composition reference, including repeated references to an already planned image; a later stale duplicate cannot bypass validation merely because its image resource was de-duplicated.
- All unique payloads in one frame must share one observer revision. Independent source/content revisions remain valid when their observer snapshot is coherent.
- Repeated valid compositions reuse the same unique-image index.
- The plan records unique images in first-use order and each composition's original index, descriptor, and resource index.
- The returned collections are read-only CPU snapshots; no pixel upload or presentation occurs.

## Neighborhood

```mermaid
classDiagram
  VisualizerImageFrameResourcePlanner ..> VisualizerFrame : reads
  VisualizerImageFrameResourcePlanner ..> IVisualizerImageResourceProvider : resolves
  VisualizerImageFrameResourcePlanner ..> VisualizerImageFrameResourcePlan : creates
  VisualizerImageFrameResourcePlan *-- VisualizerPlannedImage
  VisualizerImageFrameResourcePlan *-- VisualizerPlannedImageComposition
  VisualizerPlannedImage --> VisualizerRetainedImagePayload
  VisualizerPlannedImageComposition --> VisualizerImageComposition
```

## Evidence boundary

This is deterministic CPU planning, provenance validation, and de-duplication. Atomic snapshots across multiple image updates are available only from snapshot-capable providers. GPU residency, upload scheduling, pixel composition, and physical-GPU performance are outside this type.
