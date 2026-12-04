namespace TheSingularityWorkshop.Visualize;

/// <summary>Resolves immutable retained-image pixel payloads by stable image identity.</summary>
/// <remarks>This is a CPU payload contract; it does not expose GPU handles or imply presentation support.</remarks>
public interface IVisualizerImageResourceProvider
{
    /// <summary>Attempts to resolve the current immutable pixel payload for an image identity.</summary>
    bool TryGetImage(VisualizerImageId id, out VisualizerRetainedImagePayload? image);
}
