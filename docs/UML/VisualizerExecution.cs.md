# UML — `VisualizerExecution.cs`

**Source:** [`VisualizerExecution.cs`](../../VisualizerExecution.cs)

## Responsibility
Bridges Visualize frame submissions into FSM_API-managed execution contexts. It creates a processing group and a reusable FSM definition; the host advances that group. It does not implement a scheduler.

## Contract and behavior
- `Submit` creates one context/handle per frame and tracks its submission wrapper.
- FSM states progress Queued → Preparing → Submitting → Completed/Failed/Cancelled.
- Preparing starts `Visualizer.RenderAsync`; a later FSM update observes task completion and records result/error/cancellation.
- Submission disposal cancels and destroys its handle; execution disposal invalidates all outstanding contexts and destroys the definition.
- The visualizer is injected; this type does not own a graphics device.

## Neighborhood
```mermaid
classDiagram
  VisualizerExecution --> Visualizer : submits frames to
  VisualizerExecution *-- VisualizerExecutionSubmission
  VisualizerExecutionSubmission --> VisualizerExecutionContext
  VisualizerExecution ..> FSM_API : creates/advances handles
  VisualizerExecutionContext --> Visualizer : RenderAsync
```

## Evidence boundary
This is FSM orchestration around asynchronous Visualizer work. It does not establish concurrent backend execution, GPU scheduling, or a second scheduler owned by Visualize.