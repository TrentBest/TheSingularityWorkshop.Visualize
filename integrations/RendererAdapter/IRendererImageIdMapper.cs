using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Visualize;

namespace TheSingularityWorkshop.Renderer.VisualizeAdapter;

/// <summary>Maps retained-image identities independently from geometry/material resource IDs.</summary>
public interface IRendererImageIdMapper
{
    /// <summary>Maps a valid Renderer retained-image identity into the Visualize image namespace.</summary>
    VisualizerImageId Map(RenderImageId sourceId);
}

/// <summary>Explicit numeric identity mapping for hosts that intentionally share retained-image allocation.</summary>
public sealed class IdentityRendererImageIdMapper : IRendererImageIdMapper
{
    /// <inheritdoc />
    public VisualizerImageId Map(RenderImageId sourceId)
    {
        if (!sourceId.IsValid)
            throw new ArgumentOutOfRangeException(nameof(sourceId), sourceId, "Renderer image ID must be valid.");
        return new VisualizerImageId(sourceId.Value);
    }
}
