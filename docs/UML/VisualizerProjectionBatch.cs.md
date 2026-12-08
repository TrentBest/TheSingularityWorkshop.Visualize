# UML — `VisualizerProjectionBatch.cs`

**Source:** [`VisualizerProjectionBatch.cs`](../../VisualizerProjectionBatch.cs)

## Responsibility
Immutable ordered collection of projection requests for one source presentation submission.

## Contract and behavior
- Requires a non-empty sequence with no null entries.
- Enforces unique destination `TargetId` values within the batch using ordinal comparison.
- Preserves caller order.
- Does not route, schedule, submit, own targets, or isolate target failures; those remain host responsibilities.

## Neighborhood
```mermaid
classDiagram
  VisualizerProjectionBatch *-- VisualizerProjectionRequest
  VisualizerProjectionRequest --> VisualizerProjectionTarget
  VisualizerProjectionRequest --> VisualizerSourceRectangle
```

## Evidence boundary
A batch is a target description only; it is not evidence that any projection was executed.