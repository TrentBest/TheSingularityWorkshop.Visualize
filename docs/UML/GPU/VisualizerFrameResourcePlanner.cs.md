# `src/GPU/VisualizerFrameResourcePlanner.cs` — coherent frame resource plan

The file defines `VisualizerFrameResourcePlan`, unique geometry/material/instance entries, and ordered `VisualizerPlannedDraw` references. `Plan(frame, resources)` delegates validation to `VisualizerFrameResolver`, carries the frame's observer position/view/projection unchanged, de-duplicates resources by logical ID in first-use order, and preserves draw order through resource-list indices. It rejects a provider that resolves one ID at different revisions within a frame.

```mermaid
classDiagram
  class VisualizerFrameResourcePlanner {
    Plan(frame,resources)
    EnsureConsistentRevision()
  }
  class VisualizerFrameResourcePlan {
    View
    Geometries
    Materials
    Instances
    Draws
  }
  VisualizerFrameResourcePlanner ..> VisualizerFrameResolver
  VisualizerFrameResourcePlanner --> VisualizerFrameResourcePlan
  VisualizerFrameResourcePlan o-- VisualizerPlannedGeometry
  VisualizerFrameResourcePlan o-- VisualizerPlannedMaterial
  VisualizerFrameResourcePlan o-- VisualizerPlannedInstances
  VisualizerFrameResourcePlan o-- VisualizerPlannedDraw
```

This is a CPU-side coherent plan, not an upload cache, native handle owner, or synchronization mechanism.
