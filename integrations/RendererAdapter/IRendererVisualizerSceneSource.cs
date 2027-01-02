using TheSingularityWorkshop.Renderer;

namespace TheSingularityWorkshop.Renderer.VisualizeAdapter;

/// <summary>
/// Optional scene-source capability that captures a Renderer snapshot together with the
/// Visualize resources belonging to that exact source revision.
/// </summary>
/// <remarks>
/// Implementations must perform one authoritative source capture and return both products
/// from it. The inherited Renderer-only method remains available to consumers that need
/// only a snapshot; composite consumers should call <see cref="CapturePresentation"/>.
/// </remarks>
public interface IRendererVisualizerSceneSource : IRenderSceneSnapshotSource
{
    /// <summary>Captures one coherent scene-and-resource publication.</summary>
    RendererVisualizerSceneCapture CapturePresentation();
}
