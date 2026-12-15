namespace TheSingularityWorkshop.Visualize;

/// <summary>A unique retained-image payload selected for one frame.</summary>
/// <param name="Id">Stable retained-image identity.</param>
/// <param name="ContentRevision">Content revision represented by the immutable payload snapshot.</param>
/// <param name="Snapshot">The CPU-side immutable pixel payload.</param>
public sealed record VisualizerPlannedImage(
    VisualizerImageId Id,
    ulong ContentRevision,
    VisualizerRetainedImagePayload Snapshot);

/// <summary>A frame composition operation mapped to its unique image-payload resource.</summary>
/// <param name="CompositionIndex">Original composition index in the frame.</param>
/// <param name="Composition">The original image identity and back-to-front layer.</param>
/// <param name="ImageResourceIndex">Index into the plan's unique image list.</param>
public sealed record VisualizerPlannedImageComposition(
    int CompositionIndex,
    VisualizerImageComposition Composition,
    int ImageResourceIndex);

/// <summary>A CPU-side snapshot of the retained-image payloads required by a frame.</summary>
public sealed class VisualizerImageFrameResourcePlan
{
    internal VisualizerImageFrameResourcePlan(
        IReadOnlyList<VisualizerPlannedImage> images,
        IReadOnlyList<VisualizerPlannedImageComposition> compositions)
    {
        Images = images;
        Compositions = compositions;
    }

    /// <summary>Gets unique immutable image payloads in first-use order.</summary>
    public IReadOnlyList<VisualizerPlannedImage> Images { get; }

    /// <summary>Gets image composition operations in the exact order supplied by the frame.</summary>
    public IReadOnlyList<VisualizerPlannedImageComposition> Compositions { get; }
}

/// <summary>Resolves and de-duplicates retained-image payloads referenced by a Visualizer frame.</summary>
public static class VisualizerImageFrameResourcePlanner
{
    /// <summary>
    /// Resolves each distinct image identity once and preserves the frame's back-to-front composition order.
    /// Providers implementing <see cref="IVisualizerImageFrameSnapshotProvider"/> are read atomically across
    /// all frame image identities. Other providers retain per-image lookup semantics.
    /// The returned plan is a CPU snapshot only; it does not upload pixels or execute a presentation backend.
    /// </summary>
    public static VisualizerImageFrameResourcePlan Plan(
        VisualizerFrame frame,
        IVisualizerImageResourceProvider resources)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(resources);

        var requestedImages = frame.ImageCompositions
            .Select(composition => composition.Image)
            .Distinct()
            .ToArray();
        var frameSnapshot = resources is IVisualizerImageFrameSnapshotProvider snapshotProvider
            ? snapshotProvider.GetImageSnapshot(requestedImages)
                ?? throw new InvalidOperationException("The image frame snapshot provider returned a null snapshot.")
            : null;

        var images = new List<VisualizerPlannedImage>();
        var imageIndices = new Dictionary<VisualizerImageId, int>();
        var compositions = new VisualizerPlannedImageComposition[frame.ImageCompositions.Count];
        ulong? frameObserverRevision = null;

        for (var compositionIndex = 0;
             compositionIndex < frame.ImageCompositions.Count;
             compositionIndex++)
        {
            var composition = frame.ImageCompositions[compositionIndex];
            if (!imageIndices.TryGetValue(composition.Image, out var imageIndex))
            {
                VisualizerRetainedImagePayload? payload;
                var found = frameSnapshot is not null
                    ? frameSnapshot.TryGetValue(composition.Image, out payload)
                    : resources.TryGetImage(composition.Image, out payload);
                if (!found || payload is null)
                    throw new InvalidOperationException(
                        $"Image composition {compositionIndex} references missing retained-image payload {composition.Image.Value}.");
                if (payload.Descriptor.Image != composition.Image)
                    throw new InvalidOperationException(
                        $"Image composition {compositionIndex} resolved payload identity {payload.Descriptor.Image.Value}, expected {composition.Image.Value}.");
                if (composition.HasProvenance &&
                    (composition.SourceBucket != payload.Descriptor.SourceBucket ||
                     composition.ContentRevision != payload.Descriptor.ContentRevision ||
                     composition.SourceRevision != payload.Descriptor.SourceRevision ||
                     composition.ObserverRevision != payload.Descriptor.ObserverRevision ||
                     composition.PixelWidth != payload.Descriptor.Width ||
                     composition.PixelHeight != payload.Descriptor.Height))
                    throw new InvalidOperationException(
                        $"Image composition {compositionIndex} provenance does not match retained-image payload {composition.Image.Value}; " +
                        "source bucket, content/source/observer revisions, and pixel extent must match.");

                // A composed image may contain independently refreshed source buckets, but every
                // retained contribution must describe the same observer snapshot. Mixing observer
                // revisions would splice incompatible views into one apparently current frame.
                if (frameObserverRevision is null)
                    frameObserverRevision = payload.Descriptor.ObserverRevision;
                else if (frameObserverRevision.Value != payload.Descriptor.ObserverRevision)
                    throw new InvalidOperationException(
                        $"Image composition {compositionIndex} uses observer revision {payload.Descriptor.ObserverRevision}, " +
                        $"but the frame already contains observer revision {frameObserverRevision.Value}; " +
                        "a coherent image frame requires one observer revision.");

                imageIndex = images.Count;
                imageIndices.Add(composition.Image, imageIndex);
                images.Add(new VisualizerPlannedImage(
                    composition.Image,
                    payload.Descriptor.ContentRevision,
                    payload));
            }

            compositions[compositionIndex] = new VisualizerPlannedImageComposition(
                compositionIndex,
                composition,
                imageIndex);
        }

        return new VisualizerImageFrameResourcePlan(
            Array.AsReadOnly(images.ToArray()),
            Array.AsReadOnly(compositions));
    }
}
