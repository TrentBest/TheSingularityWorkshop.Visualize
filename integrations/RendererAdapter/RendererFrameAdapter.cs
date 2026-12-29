using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Visualize;

namespace TheSingularityWorkshop.Renderer.VisualizeAdapter;

/// <summary>Maps the Workshop Renderer frame contract to Visualize without changing upstream decisions.</summary>
/// <remarks>
/// This adapter belongs at the integration boundary rather than in either core package:
/// Renderer does not depend on Visualize, and Visualize does not depend on a particular Renderer version.
/// Resource IDs pass through an explicit mapper. The default mapper preserves numeric identity only for
/// hosts that intentionally share ID allocation; it does not imply that resource content is shared.
/// Command order, transforms, ranges, entity IDs, and representation choices are preserved.
/// </remarks>
public sealed class RendererFrameAdapter : IVisualizerFrameAdapter<RenderFrame>
{
    private readonly IRendererResourceIdMapper _resourceIdMapper;
    private readonly IRendererImageIdMapper _imageIdMapper;

    /// <summary>Creates an adapter using the explicit numeric-identity mapping convention.</summary>
    public RendererFrameAdapter()
        : this(new IdentityRendererResourceIdMapper(), new IdentityRendererImageIdMapper())
    {
    }

    /// <summary>Creates an adapter using a host-provided resource namespace mapping.</summary>
    /// <param name="resourceIdMapper">Maps Renderer resource IDs to Visualize resource IDs.</param>
    public RendererFrameAdapter(IRendererResourceIdMapper resourceIdMapper)
        : this(resourceIdMapper, new IdentityRendererImageIdMapper())
    {
    }

    /// <summary>Creates an adapter with independent geometry/material and retained-image namespace mappings.</summary>
    public RendererFrameAdapter(IRendererResourceIdMapper resourceIdMapper, IRendererImageIdMapper imageIdMapper)
    {
        _resourceIdMapper = resourceIdMapper ?? throw new ArgumentNullException(nameof(resourceIdMapper));
        _imageIdMapper = imageIdMapper ?? throw new ArgumentNullException(nameof(imageIdMapper));
    }

    /// <inheritdoc />
    public VisualizerFrame Adapt(RenderFrame sourceFrame)
    {
        ArgumentNullException.ThrowIfNull(sourceFrame);

        var view = sourceFrame.View;
        var commands = new VisualizerDrawCommand[sourceFrame.Commands.Count];

        for (var i = 0; i < sourceFrame.Commands.Count; i++)
        {
            var source = sourceFrame.Commands[i];
            commands[i] = new VisualizerDrawCommand(
                MapResource(source.Geometry, nameof(source.Geometry)),
                MapResource(source.Material, nameof(source.Material)),
                source.WorldTransform,
                source.IndexCount,
                source.FirstIndex,
                source.BaseVertex,
                MapRepresentation(source.Representation),
                source.Instances.IsValid
                    ? MapResource(source.Instances, nameof(source.Instances))
                    : default,
                source.InstanceCount,
                source.FirstInstance,
                new VisualizerEntityId(source.Entity.Value),
                new VisualizerEntityPartId(source.PartId.Value),
                source.SemanticRole);
        }

        var imageCompositions = new VisualizerImageComposition[sourceFrame.ImageCompositions.Count];
        for (var i = 0; i < sourceFrame.ImageCompositions.Count; i++)
        {
            var source = sourceFrame.ImageCompositions[i];
            var mappedImage = _imageIdMapper.Map(source.Image);
            if (!mappedImage.IsValid)
                throw new InvalidOperationException(
                    $"The Renderer image ID mapper returned an invalid Visualize ID (source ID {source.Image.Value}).");

            imageCompositions[i] = new VisualizerImageComposition(
                mappedImage,
                source.SourceBucket,
                source.ContentRevision,
                source.SourceRevision,
                source.ObserverRevision,
                source.PixelWidth,
                source.PixelHeight,
                source.Layer);
        }

        return new VisualizerFrame(
            new VisualizerView(view.ObserverPosition, view.View, view.Projection),
            commands,
            imageCompositions);
    }

    /// <summary>
    /// Adapts a frame while retaining Renderer source provenance beside the Visualizer frame.
    /// </summary>
    /// <remarks>
    /// Source identity and revision are adapter metadata, not graphics-backend state. This keeps
    /// VisualizerFrame API-neutral while allowing hosts and proof manifests to retain the exact
    /// authoritative snapshot that produced the ordered commands.
    /// </remarks>
    public RendererVisualizerFrame AdaptWithProvenance(RenderFrame sourceFrame)
    {
        ArgumentNullException.ThrowIfNull(sourceFrame);
        return new RendererVisualizerFrame(
            Adapt(sourceFrame),
            sourceFrame.SourceId,
            sourceFrame.SourceRevision,
            sourceFrame.SourceRevisionId,
            sourceFrame.ObserverId,
            sourceFrame.ObserverRevision,
            sourceFrame.CoordinateFrame,
            sourceFrame.SpatialUnit);
    }


    /// <summary>
    /// Materializes and adapts an already-selected immutable Renderer scene snapshot for one host observer.
    /// </summary>
    /// <remarks>
    /// The snapshot producer remains responsible for running its authoritative observer/representation
    /// evaluation and constructing the snapshot from the accepted result. This boundary stamps the
    /// exact snapshot and host observer revisions onto the frame; it does not run policy or invent a view.
    /// </remarks>
    public RendererVisualizerFrame AdaptSnapshot(
        RenderSceneSnapshot snapshot,
        RenderView view,
        string observerId,
        long observerRevision)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(observerId);
        ArgumentOutOfRangeException.ThrowIfNegative(observerRevision);

        return AdaptWithProvenance(snapshot.CreateFrame(view, observerId, observerRevision));
    }

    private VisualizerResourceId MapResource(RenderResourceId sourceId, string resourceRole)
    {
        var mapped = _resourceIdMapper.Map(sourceId);
        if (!mapped.IsValid)
        {
            throw new InvalidOperationException(
                $"The Renderer resource ID mapper returned an invalid Visualize ID for {resourceRole} (source ID {sourceId.Value}).");
        }

        return mapped;
    }

    private static VisualizerRepresentation MapRepresentation(RendererRepresentation representation) =>
        representation switch
        {
            RendererRepresentation.Semantic => VisualizerRepresentation.Semantic,
            RendererRepresentation.Aggregate => VisualizerRepresentation.Aggregate,
            RendererRepresentation.Distant => VisualizerRepresentation.Distant,
            RendererRepresentation.Near => VisualizerRepresentation.Near,
            RendererRepresentation.Interactive => VisualizerRepresentation.Interactive,
            _ => throw new ArgumentOutOfRangeException(
                nameof(representation),
                representation,
                "The Renderer representation has no Visualize mapping.")
        };
}
