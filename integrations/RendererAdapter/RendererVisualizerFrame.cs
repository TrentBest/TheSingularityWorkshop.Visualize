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
    internal RendererVisualizerFrame(VisualizerFrame frame, string? sourceId, long sourceRevision, string? sourceRevisionId, string? observerId, long observerRevision, string? coordinateFrame, string? spatialUnit)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRevision);
        if (sourceId is null && sourceRevision != 0)
            throw new ArgumentException("A source revision requires a source identifier.", nameof(sourceRevision));
        if (sourceId is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        if (sourceRevisionId is not null && string.IsNullOrWhiteSpace(sourceRevisionId))
            throw new ArgumentException("A source revision identifier cannot be empty or whitespace.", nameof(sourceRevisionId));
        if (sourceId is null && sourceRevisionId is not null)
            throw new ArgumentException("A source revision identifier requires a source identifier.", nameof(sourceRevisionId));
        ArgumentOutOfRangeException.ThrowIfNegative(observerRevision);
        if (observerId is null && observerRevision != 0)
            throw new ArgumentException("An observer revision requires an observer identifier.", nameof(observerRevision));
        if (observerId is not null && string.IsNullOrWhiteSpace(observerId))
            throw new ArgumentException("An observer identifier cannot be empty or whitespace.", nameof(observerId));
        if (observerId is not null && sourceId is null)
            throw new ArgumentException("Observer provenance requires source provenance.", nameof(observerId));
        if ((coordinateFrame is null) != (spatialUnit is null))
            throw new ArgumentException("Coordinate-frame and spatial-unit provenance must be supplied together.", nameof(coordinateFrame));
        if (coordinateFrame is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(coordinateFrame);
            ArgumentException.ThrowIfNullOrWhiteSpace(spatialUnit);
            if (sourceId is null)
                throw new ArgumentException("Spatial provenance requires source provenance.", nameof(coordinateFrame));
        }

        Frame = frame;
        SourceId = sourceId;
        SourceRevision = sourceRevision;
        SourceRevisionId = sourceRevisionId;
        ObserverId = observerId;
        ObserverRevision = observerRevision;
        CoordinateFrame = coordinateFrame;
        SpatialUnit = spatialUnit;
    }

    /// <summary>Gets the backend-neutral frame snapshot.</summary>
    public VisualizerFrame Frame { get; }

    /// <summary>Gets the authoritative source identifier, or null when the source frame is unprovenanced.</summary>
    public string? SourceId { get; }

    /// <summary>Gets the exact source revision used to produce the frame.</summary>
    public long SourceRevision { get; }

    /// <summary>Gets the opaque source-owned revision token, when supplied by Renderer.</summary>
    public string? SourceRevisionId { get; }

    /// <summary>Gets whether explicit source provenance was supplied by Renderer.</summary>
    public bool HasSourceProvenance => SourceId is not null;

    /// <summary>Gets the observer identity used by Renderer, or null when no observer provenance was supplied.</summary>
    public string? ObserverId { get; }

    /// <summary>Gets the observer revision used by Renderer.</summary>
    public long ObserverRevision { get; }

    /// <summary>Gets whether explicit observer provenance was supplied by Renderer.</summary>
    public bool HasObserverProvenance => ObserverId is not null;

    /// <summary>Gets the source coordinate-frame identity, or null when spatial provenance was not supplied.</summary>
    public string? CoordinateFrame { get; }

    /// <summary>Gets the source spatial unit, or null when spatial provenance was not supplied.</summary>
    public string? SpatialUnit { get; }

    /// <summary>Gets whether coordinate-frame and spatial-unit provenance were supplied together.</summary>
    public bool HasSpatialProvenance => CoordinateFrame is not null;
}
