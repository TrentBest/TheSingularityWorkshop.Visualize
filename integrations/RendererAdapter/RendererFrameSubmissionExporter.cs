using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

namespace TheSingularityWorkshop.Renderer.VisualizeAdapter;

/// <summary>Exports a Renderer-selected frame through Visualize's established browser v1 transport.</summary>
/// <remarks>
/// This integration helper is the provenance-preserving seam between RendererFrameAdapter and
/// VisualizerFrameSubmissionExporter. It does not select a frame, resolve host resources, or own
/// browser/WebGPU lifecycle. The caller must provide the resource provider for the adapted frame.
/// </remarks>
public static class RendererFrameSubmissionExporter
{
    /// <summary>
    /// Creates a Renderer frame from an accepted immutable scene snapshot and exports the browser v1 envelope.
    /// </summary>
    /// <remarks>
    /// The caller must have completed authoritative observer/representation evaluation before creating
    /// the snapshot. This convenience method does not select representations or infer revision coherence.
    /// </remarks>
    public static string ExportSnapshot(
        RenderSceneSnapshot snapshot,
        RenderView view,
        string observerId,
        long observerRevision,
        IVisualizerResourceProvider resources,
        RendererFrameAdapter? adapter = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(resources);

        var frameAdapter = adapter ?? new RendererFrameAdapter();
        var rendererFrame = frameAdapter.AdaptSnapshot(snapshot, view, observerId, observerRevision);
        return Export(rendererFrame, resources);
    }

    /// <summary>Exports the adapted frame and its exact Renderer source/observer provenance.</summary>
    public static string Export(
        RendererVisualizerFrame rendererFrame,
        IVisualizerResourceProvider resources)
    {
        ArgumentNullException.ThrowIfNull(rendererFrame);
        ArgumentNullException.ThrowIfNull(resources);

        var provenance = new VisualizerFrameProvenance(
            rendererFrame.SourceId,
            rendererFrame.SourceRevision,
            rendererFrame.SourceRevisionId,
            rendererFrame.ObserverId,
            rendererFrame.ObserverRevision,
            rendererFrame.CoordinateFrame,
            rendererFrame.SpatialUnit);

        return VisualizerFrameSubmissionExporter.Export(
            rendererFrame.Frame,
            resources,
            provenance);
    }
}
