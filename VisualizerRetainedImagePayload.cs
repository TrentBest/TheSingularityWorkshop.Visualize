namespace TheSingularityWorkshop.Visualize;

/// <summary>Supported CPU image-payload pixel encodings.</summary>
public enum VisualizerImagePixelFormat
{
    /// <summary>Four bytes per pixel: sRGB-encoded red, green and blue, followed by linear alpha.</summary>
    Rgba8Srgb = 1
}

/// <summary>A positive-size, top-left-origin rectangle in image pixel coordinates.</summary>
public readonly record struct VisualizerImageRectangle
{
    /// <summary>Creates a pixel rectangle.</summary>
    public VisualizerImageRectangle(int x, int y, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>Gets the left pixel coordinate.</summary>
    public int X { get; }
    /// <summary>Gets the top pixel coordinate.</summary>
    public int Y { get; }
    /// <summary>Gets the rectangle width in pixels.</summary>
    public int Width { get; }
    /// <summary>Gets the rectangle height in pixels.</summary>
    public int Height { get; }

    internal void ValidateWithin(int width, int height)
    {
        if ((long)X + Width > width || (long)Y + Height > height)
            throw new ArgumentOutOfRangeException(nameof(VisualizerImageRectangle),
                "The dirty rectangle must be fully contained within the image extent.");
    }
}

/// <summary>
/// Immutable CPU-side pixel payload for one retained image content revision.
/// </summary>
/// <remarks>
/// Pixels are row-major from the top-left. RGBA8 sRGB stores encoded RGB channels and
/// linear alpha. Row pitch may include padding; GetRowBytes exposes only active pixel bytes.
/// The payload owns a defensive copy and exposes no mutable backing array. It owns no GPU
/// allocation, synchronization primitive, or presentation surface.
/// </remarks>
public sealed class VisualizerRetainedImagePayload
{
    private readonly byte[] _pixels;

    /// <summary>Creates an immutable retained-image payload from caller-owned pixel bytes.</summary>
    public VisualizerRetainedImagePayload(
        VisualizerRetainedImageDescriptor descriptor,
        VisualizerImagePixelFormat pixelFormat,
        int rowPitchBytes,
        ReadOnlySpan<byte> pixels)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        var bytesPerPixel = GetBytesPerPixel(pixelFormat);
        var activeRowBytes = checked(descriptor.Width * bytesPerPixel);
        if (rowPitchBytes < activeRowBytes)
            throw new ArgumentOutOfRangeException(nameof(rowPitchBytes),
                "Row pitch must be at least the active pixel width in bytes.");

        var expectedLength = checked(rowPitchBytes * descriptor.Height);
        if (pixels.Length != expectedLength)
            throw new ArgumentException(
                "Pixel payload length must equal row pitch multiplied by image height.",
                nameof(pixels));

        Descriptor = descriptor;
        PixelFormat = pixelFormat;
        RowPitchBytes = rowPitchBytes;
        _pixels = pixels.ToArray();
    }

    /// <summary>Gets the retained-image identity and source/content revisions.</summary>
    public VisualizerRetainedImageDescriptor Descriptor { get; }

    /// <summary>Gets the pixel encoding.</summary>
    public VisualizerImagePixelFormat PixelFormat { get; }

    /// <summary>Gets the number of bytes between consecutive row starts.</summary>
    public int RowPitchBytes { get; }

    /// <summary>Gets a read-only span containing active pixel bytes for one row, excluding row padding.</summary>
    public ReadOnlySpan<byte> GetRowBytes(int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        if (row >= Descriptor.Height)
            throw new ArgumentOutOfRangeException(nameof(row));

        var activeRowBytes = checked(Descriptor.Width * GetBytesPerPixel(PixelFormat));
        return _pixels.AsSpan(checked(row * RowPitchBytes), activeRowBytes);
    }

    /// <summary>Returns a defensive copy of the complete payload, including row padding.</summary>
    public byte[] CopyPixels() => (byte[])_pixels.Clone();

    internal byte[] CopyStorage() => (byte[])_pixels.Clone();

    internal static int GetBytesPerPixel(VisualizerImagePixelFormat pixelFormat) =>
        pixelFormat switch
        {
            VisualizerImagePixelFormat.Rgba8Srgb => 4,
            _ => throw new ArgumentOutOfRangeException(nameof(pixelFormat), pixelFormat,
                "The image pixel format is not supported.")
        };
}

/// <summary>
/// CPU-side retained image payload store with immutable full snapshots and bounded copy-on-write updates.
/// </summary>
/// <remarks>
/// Updates are accepted only when their base content revision matches the current payload.
/// The store is thread-safe for individual operations, and GetImageSnapshot captures a requested
/// multi-image set under one lock. Providers without the snapshot interface require caller-side
/// serialization when multi-image atomicity is needed. No GPU upload or presentation is performed.
/// </remarks>
public sealed class VisualizerRetainedImagePayloadStore : IVisualizerImageFrameSnapshotProvider
{
    private readonly object _gate = new();
    private readonly Dictionary<VisualizerImageId, VisualizerRetainedImagePayload> _payloads = [];

    /// <summary>Registers an initial payload or replaces it with a strictly newer full content revision.</summary>
    public void Set(VisualizerRetainedImagePayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        lock (_gate)
        {
            var image = payload.Descriptor.Image;
            if (_payloads.TryGetValue(image, out var current) &&
                payload.Descriptor.ContentRevision <= current.Descriptor.ContentRevision)
                throw new InvalidOperationException(
                    $"Image {image.Value} replacement revision {payload.Descriptor.ContentRevision} must be newer than current revision {current.Descriptor.ContentRevision}.");

            _payloads[image] = payload;
        }
    }

    /// <summary>Removes a retained image and its current pixel payload.</summary>
    public bool Remove(VisualizerImageId image)
    {
        lock (_gate)
            return _payloads.Remove(image);
    }

    /// <summary>Captures all requested current payloads under one lock for a coherent frame snapshot.</summary>
    /// <remarks>Missing identities are omitted; returned payloads are immutable snapshots.</remarks>
    public IReadOnlyDictionary<VisualizerImageId, VisualizerRetainedImagePayload> GetImageSnapshot(
        IReadOnlyCollection<VisualizerImageId> images)
    {
        ArgumentNullException.ThrowIfNull(images);
        lock (_gate)
        {
            var snapshot = new Dictionary<VisualizerImageId, VisualizerRetainedImagePayload>();
            foreach (var id in images.Distinct())
                if (_payloads.TryGetValue(id, out var payload))
                    snapshot.Add(id, payload);
            return snapshot;
        }
    }

    /// <summary>Attempts to resolve the immutable current payload for an image identity.</summary>
    public bool TryGetImage(
        VisualizerImageId id,
        out VisualizerRetainedImagePayload? image)
    {
        lock (_gate)
            return _payloads.TryGetValue(id, out image);
    }

    /// <summary>
    /// Applies a top-left-origin dirty rectangle when the base content revision matches.
    /// The new descriptor must retain the image identity and extent and advance content revision.
    /// Returns false for a missing image or stale base revision; invalid patch data throws.
    /// </summary>
    public bool TryApplyPatch(
        VisualizerRetainedImageDescriptor updatedDescriptor,
        ulong baseContentRevision,
        VisualizerImageRectangle dirtyRectangle,
        int patchRowPitchBytes,
        VisualizerImagePixelFormat pixelFormat,
        ReadOnlySpan<byte> patchPixels,
        out VisualizerRetainedImagePayload? updated)
    {
        ArgumentNullException.ThrowIfNull(updatedDescriptor);
        lock (_gate)
        {
            if (!_payloads.TryGetValue(updatedDescriptor.Image, out var current))
            {
                updated = null;
                return false;
            }

            if (current.Descriptor.ContentRevision != baseContentRevision)
            {
                updated = null;
                return false;
            }

            if (updatedDescriptor.ContentRevision <= baseContentRevision)
                throw new ArgumentOutOfRangeException(nameof(updatedDescriptor),
                    "A patch must advance the image content revision.");
            if (updatedDescriptor.Width != current.Descriptor.Width ||
                updatedDescriptor.Height != current.Descriptor.Height ||
                updatedDescriptor.SourceBucket != current.Descriptor.SourceBucket)
                throw new ArgumentException(
                    "A bounded patch must preserve image extent and source bucket; use a full payload replacement otherwise.",
                    nameof(updatedDescriptor));
            _ = VisualizerRetainedImagePayload.GetBytesPerPixel(pixelFormat);
            if (pixelFormat != current.PixelFormat)
                throw new ArgumentException(
                    "A bounded patch must use the current image pixel format.",
                    nameof(pixelFormat));

            dirtyRectangle.ValidateWithin(current.Descriptor.Width, current.Descriptor.Height);

            var activePatchRowBytes = checked(dirtyRectangle.Width *
                VisualizerRetainedImagePayload.GetBytesPerPixel(pixelFormat));
            if (patchRowPitchBytes < activePatchRowBytes)
                throw new ArgumentOutOfRangeException(nameof(patchRowPitchBytes),
                    "Patch row pitch must be at least the active dirty-rectangle width in bytes.");

            var expectedPatchLength = checked(patchRowPitchBytes * dirtyRectangle.Height);
            if (patchPixels.Length != expectedPatchLength)
                throw new ArgumentException(
                    "Patch payload length must equal patch row pitch multiplied by dirty-rectangle height.",
                    nameof(patchPixels));

            var nextPixels = current.CopyStorage();
            for (var row = 0; row < dirtyRectangle.Height; row++)
            {
                var sourceOffset = checked(row * patchRowPitchBytes);
                var destinationOffset = checked(
                    (dirtyRectangle.Y + row) * current.RowPitchBytes +
                    dirtyRectangle.X * VisualizerRetainedImagePayload.GetBytesPerPixel(pixelFormat));

                patchPixels.Slice(sourceOffset, activePatchRowBytes).CopyTo(
                    nextPixels.AsSpan(destinationOffset, activePatchRowBytes));
            }

            updated = new VisualizerRetainedImagePayload(
                updatedDescriptor,
                current.PixelFormat,
                current.RowPitchBytes,
                nextPixels);
            _payloads[updatedDescriptor.Image] = updated;
            return true;
        }
    }
}
