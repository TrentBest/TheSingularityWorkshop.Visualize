using System.Numerics;

namespace TheSingularityWorkshop.Visualize;

/// <summary>
/// Immutable CPU reference image produced by depth-aware reprojection of a retained image.
/// Uncovered target pixels are transparent; this is not a GPU resource or presentation surface.
/// </summary>
public sealed class VisualizerReprojectedImage
{
    private readonly byte[] _pixels;

    internal VisualizerReprojectedImage(
        VisualizerRetainedImageDescriptor sourceDescriptor,
        int width,
        int height,
        int rowPitchBytes,
        byte[] pixels,
        VisualizerReprojectedCoverage coverage)
    {
        SourceDescriptor = sourceDescriptor;
        Width = width;
        Height = height;
        RowPitchBytes = rowPitchBytes;
        _pixels = pixels;
        Coverage = coverage;
    }

    /// <summary>Gets the immutable source descriptor from which this target image was derived.</summary>
    public VisualizerRetainedImageDescriptor SourceDescriptor { get; }

    /// <summary>Gets the target image width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the target image height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the number of bytes between consecutive target rows.</summary>
    public int RowPitchBytes { get; }

    /// <summary>Gets the target pixel coverage and source-pixel mapping.</summary>
    public VisualizerReprojectedCoverage Coverage { get; }

    /// <summary>Gets the number of target pixels backed by a projected source sample.</summary>
    public int CoveredPixelCount => Coverage.CoveredPixelCount;

    /// <summary>Gets whether every target pixel has valid projected source coverage.</summary>
    public bool IsComplete => Coverage.IsComplete;

    /// <summary>Gets a read-only span containing one complete RGBA8 target row.</summary>
    public ReadOnlySpan<byte> GetRowBytes(int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        if (row >= Height)
            throw new ArgumentOutOfRangeException(nameof(row));
        return _pixels.AsSpan(checked(row * RowPitchBytes), RowPitchBytes);
    }

    /// <summary>Returns a defensive copy of the complete tightly packed RGBA8 target image.</summary>
    public byte[] CopyPixels() => (byte[])_pixels.Clone();
}

/// <summary>
/// CPU reference reprojection that uses world-space coverage and nearest-depth selection to copy retained pixels.
/// It preserves holes as transparent pixels instead of stretching stale content into disoccluded regions.
/// </summary>
public static class VisualizerRetainedImageReprojector
{
    /// <summary>
    /// Reprojects an immutable retained image into a target view and copies the selected source pixels.
    /// The coverage grid must describe the same source extent as the payload. When multiple source
    /// samples land on one target pixel, the coverage contract selects the nearest normalized depth.
    /// Uncovered target pixels remain transparent RGBA (all zero bytes).
    /// </summary>
    /// <param name="source">Immutable source pixel payload.</param>
    /// <param name="coverage">World-space source coverage with one sample per source pixel.</param>
    /// <param name="targetView">Target observer view matrix.</param>
    /// <param name="targetProjection">Target projection matrix.</param>
    /// <param name="targetWidth">Target image width in pixels.</param>
    /// <param name="targetHeight">Target image height in pixels.</param>
    /// <returns>A tightly packed CPU-side target image plus its explicit coverage map.</returns>
    public static VisualizerReprojectedImage Reproject(
        VisualizerRetainedImagePayload source,
        VisualizerRetainedImageCoverage coverage,
        Matrix4x4 targetView,
        Matrix4x4 targetProjection,
        int targetWidth,
        int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(coverage);
        if (coverage.Width != source.Descriptor.Width || coverage.Height != source.Descriptor.Height)
            throw new ArgumentException(
                "World-space coverage extent must match the retained-image source extent.",
                nameof(coverage));

        var projected = coverage.Reproject(targetView, targetProjection, targetWidth, targetHeight);
        var bytesPerPixel = VisualizerRetainedImagePayload.GetBytesPerPixel(source.PixelFormat);
        var targetRowPitch = checked(targetWidth * bytesPerPixel);
        var targetBytes = new byte[checked(targetRowPitch * targetHeight)];
        var sourceBytes = source.CopyPixels();

        for (var y = 0; y < targetHeight; y++)
        {
            for (var x = 0; x < targetWidth; x++)
            {
                if (!projected.TryGetSourcePixelIndex(x, y, out var sourcePixelIndex))
                    continue;

                var sourceX = sourcePixelIndex % source.Descriptor.Width;
                var sourceY = sourcePixelIndex / source.Descriptor.Width;
                var sourceOffset = checked(sourceY * source.RowPitchBytes + sourceX * bytesPerPixel);
                var targetOffset = checked(y * targetRowPitch + x * bytesPerPixel);
                Array.Copy(sourceBytes, sourceOffset, targetBytes, targetOffset, bytesPerPixel);
            }
        }

        return new VisualizerReprojectedImage(
            source.Descriptor,
            targetWidth,
            targetHeight,
            targetRowPitch,
            targetBytes,
            projected);
    }
}
