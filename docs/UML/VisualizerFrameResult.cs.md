# UML — `VisualizerFrameResult.cs`

**Source:** [`VisualizerFrameResult.cs`](../../VisualizerFrameResult.cs)

## Responsibility
Immutable outcome record for one backend frame submission.

## Contract
- Captures backend frame number and submitted draw count.
- Optional CPU submission and GPU execution durations reject negative values.
- `WasPresented` is the backend's report that the frame was presented.
- Constructor rejects negative frame numbers and draw counts.

## Neighborhood
```mermaid
classDiagram
  class VisualizerFrameResult {
    <<record>>
    +FrameNumber long
    +SubmittedDrawCount int
    +CpuSubmissionTime TimeSpan?
    +GpuExecutionTime TimeSpan?
    +WasPresented bool
  }
  IVisualizerBackend ..> VisualizerFrameResult : returns
  Visualizer --> VisualizerFrameResult : forwards
  VisualizerExecutionSubmission --> VisualizerFrameResult : exposes Result
```

## Evidence boundary
Timing fields are optional backend-reported observations, not comparable benchmarks by themselves. A true `WasPresented` value must be supported by the concrete backend's behavior.