namespace TheSingularityWorkshop.Visualize;

/// <summary>Resolves immutable retained-image pixel payloads by stable image identity.</summary>
/// <remarks>This is a CPU payload contract; it does not expose GPU handles or imply presentation support.</remarks>
public interface IVisualizerImageResourceProvider
{
    /// <summary>Attempts to resolve the current immutable pixel payload for an image identity.</summary>
    bool TryGetImage(VisualizerImageId id, out VisualizerRetainedImagePayload? image);
}

/// <summary>Provides an atomic CPU snapshot of multiple retained-image payloads for one frame.</summary>
/// <remarks>Implementations must capture all requested identities under one synchronization boundary. Missing identities are omitted and reported by the frame planner.</remarks>
public interface IVisualizerImageFrameSnapshotProvider : IVisualizerImageResourceProvider
{
    /// <summary>Gets one immutable lookup snapshot for the requested image identities.</summary>
    IReadOnlyDictionary<VisualizerImageId, VisualizerRetainedImagePayload> GetImageSnapshot(
        IReadOnlyCollection<VisualizerImageId> images);
}
