using TheSingularityWorkshop.Visualize;

namespace TheSingularityWorkshop.Renderer.VisualizeAdapter;

/// <summary>
/// Carries a Visualizer frame together with the Renderer source snapshot that produced it.
/// </summary>
/// <remarks>
/// This adapter-owned sidecar preserves provenance without adding Renderer-specific fields to
/// VisualizerFrame or creating a dependency from Visualize's core contracts back to Renderer.
/// </remarks>
public sealed class RendererVisualizerFrame
{
    internal RendererVisualizerFrame(VisualizerFrame frame, string? sourceId, long sourceRevision)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRevision);
        if (sourceId is null && sourceRevision != 0)
            throw new ArgumentException("A source revision requires a source identifier.", nameof(sourceRevision));
        if (sourceId is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);

        Frame = frame;
        SourceId = sourceId;
        SourceRevision = sourceRevision;
    }

    /// <summary>Gets the backend-neutral frame snapshot.</summary>
    public VisualizerFrame Frame { get; }

    /// <summary>Gets the authoritative source identifier, or null when the source frame is unprovenanced.</summary>
    public string? SourceId { get; }

    /// <summary>Gets the exact source revision used to produce the frame.</summary>
    public long SourceRevision { get; }

    /// <summary>Gets whether explicit source provenance was supplied by Renderer.</summary>
    public bool HasSourceProvenance => SourceId is not null;
}
