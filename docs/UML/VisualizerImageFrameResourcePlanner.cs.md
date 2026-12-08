# UML — `VisualizerImageFrameResourcePlanner.cs`

**Source:** [`VisualizerImageFrameResourcePlanner.cs`](../../VisualizerImageFrameResourcePlanner.cs)

## Responsibility
Builds a CPU-side frame resource plan for retained-image compositions by resolving each distinct image identity once and preserving the original composition order.

## Contract and behavior
- `Plan` rejects null frame/provider inputs.
- First use of an image identity resolves its immutable payload and verifies that the payload descriptor identity matches the requested identity.
- Repeated compositions reuse the same unique-image index.
- The plan records unique images in first-use order and each composition's original index, descriptor, and resource index.
- The returned collections are read-only snapshots; no pixel upload or presentation occurs.

## Neighborhood
```mermaid
classDiagram
  VisualizerImageFrameResourcePlanner ..> VisualizerFrame : reads
  VisualizerImageFrameResourcePlanner ..> IVisualizerImageResourceProvider : resolves
  VisualizerImageFrameResourcePlanner ..> VisualizerImageFrameResourcePlan : creates
  VisualizerImageFrameResourcePlan *-- VisualizerPlannedImage
  VisualizerImageFrameResourcePlan *-- VisualizerPlannedImageComposition
  VisualizerPlannedImage --> VisualizerRetainedImagePayload
```

## Evidence boundary
This is deterministic CPU planning/deduplication. Atomic snapshots across multiple image updates, GPU residency, upload scheduling, and composition are outside this type.