using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Visualize;

namespace TheSingularityWorkshop.Renderer.VisualizeAdapter;

/// <summary>
/// Immutable, host-neutral capture of one Renderer scene revision and the Visualize resources
/// that resolve that exact scene.
/// </summary>
/// <remarks>
/// The resource provider is optional for Renderer-only sources. When present, it must be
/// revision-bound to <see cref="Snapshot"/>; consumers must not pair it with another snapshot.
/// </remarks>
public sealed class RendererVisualizerSceneCapture
{
    /// <summary>Creates a capture pairing one Renderer snapshot with its matching Visualize resources.</summary>
    /// <param name="snapshot">The immutable Renderer scene snapshot.</param>
    /// <param name="resources">Resources bound to the same scene revision, or null for Renderer-only sources.</param>
    public RendererVisualizerSceneCapture(
        RenderSceneSnapshot snapshot,
        IVisualizerResourceProvider? resources = null)
    {
        Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        if (resources is not null &&
            resources is IRendererVisualizerSceneResourceRevision revision &&
            (!StringComparer.Ordinal.Equals(revision.SourceId, snapshot.SourceId) ||
             revision.SourceRevision != snapshot.SourceRevision))
        {
            throw new ArgumentException(
                "The Visualize resource provider does not belong to the supplied Renderer scene revision.",
                nameof(resources));
        }

        Resources = resources;
    }

    /// <summary>The immutable Renderer scene snapshot for this capture.</summary>
    public RenderSceneSnapshot Snapshot { get; }

    /// <summary>The matching Visualize resource provider, or null for Renderer-only sources.</summary>
    public IVisualizerResourceProvider? Resources { get; }

    /// <summary>Whether this capture includes resources for Visualize realization.</summary>
    public bool HasVisualizerResources => Resources is not null;
}

/// <summary>Optional provenance contract for resource providers bound to one Renderer scene revision.</summary>
public interface IRendererVisualizerSceneResourceRevision
{
    /// <summary>The Renderer source identity associated with these resources.</summary>
    string SourceId { get; }

    /// <summary>The Renderer source revision associated with these resources.</summary>
    long SourceRevision { get; }
}
