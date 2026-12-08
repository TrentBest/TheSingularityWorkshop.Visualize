# `integrations/GuiSvg/GuiSvgVisualizerBackend.cs` — source-backed UML

## Responsibility

Concrete Visualize backend that translates a `VisualizerFrame` into a GUI.SVG scene tree and serializes it either to a file or to a synchronous host-provided string sink. This is a CPU-side SVG manifestation path; SVG animation nodes are presentation instructions, not FSM execution.

## Class diagram

```mermaid
classDiagram
  class IVisualizerBackend
  class GuiSvgVisualizerBackend {
    -string outputPath
    -Action~string~ svgSink
    -SvgGuiRenderer renderer
    -long frame
    +VisualizerCapabilities Capabilities
    +RenderAsync(frame, resources, cancellationToken) ValueTask
    -Project(position, matrix, camera) Vector2
    -Color(color) string
  }
  class VisualizerFrame
  class IVisualizerResourceProvider
  class SvgGuiRenderer
  IVisualizerBackend <|.. GuiSvgVisualizerBackend
  GuiSvgVisualizerBackend --> VisualizerFrame
  GuiSvgVisualizerBackend --> IVisualizerResourceProvider
  GuiSvgVisualizerBackend --> SvgGuiRenderer
```

## Observed behavior

- Constructor overloads select file output or an in-memory `Action<string>` sink; the sink is invoked synchronously during rendering.
- Validates required paths, sinks, colours, and scene labels.
- Resolves geometry and material for every draw command and resolves instance buffers when referenced; unresolved resources fail rather than silently disappearing.
- Walks command, instance, and indexed-triangle ranges; applies world/instance transforms and material/instance tint.
- Optionally applies the frame view and projection matrices using CPU-side projection.
- Builds a GUI.SVG scene with accessible scene text, background, optional guide grid, triangles, and optional decorative route animation.
- Checks cancellation before work and while traversing commands; reports submitted draw count and elapsed time through the backend result.

## Dependencies and boundary

Depends on Visualize core contracts and GUI.SVG's `GuiBuilder` / `SvgGuiRenderer`. It does not own GUI layout policy, authoritative simulation state, a GPU device, or a host window/presenter.

## Evidence and constraints

The GUI.SVG integration proofs and package-only integration tests exercise this adapter. SVG output demonstrates CPU-side geometry manifestation and scene serialization only; it does not demonstrate native GPU submission, hardware performance, or that SVG animation advances application state.

## Source

- `integrations/GuiSvg/GuiSvgVisualizerBackend.cs`
- `integrations/GuiSvg/TheSingularityWorkshop.Visualize.GUI.SVG.csproj`
- `integrations/GuiSvg/Proof/Program.cs`
