namespace TheSingularityWorkshop.Visualize;

/// <summary>
/// One retained image projected into the target frame and assigned a back-to-front composition layer.
/// </summary>
/// <param name="Image">The immutable CPU reference image to compose.</param>
/// <param name="Layer">The explicit back-to-front layer; lower values are composed first.</param>
public sealed record VisualizerRetainedImageCompositionLayer(
    VisualizerReprojectedImage Image,
    int Layer);

/// <summary>
/// Immutable CPU reference result of composing retained image layers using source-over alpha blending.
/// </summary>
/// <remarks>
/// The result is a deterministic pixel artifact, not a GPU resource or presentation surface.
/// Coverage means at least one input layer projected a source sample to the target pixel; it does
/// not imply that the resulting pixel is opaque or that the result is valid for another observer.
/// </remarks>
public sealed class VisualizerCompositedRetainedImage
{
    private readonly byte[] _pixels;
    private readonly bool[] _coverage;

    internal VisualizerCompositedRetainedImage(
        int width,
        int height,
        byte[] pixels,
        bool[] coverage,
        IReadOnlyList<VisualizerRetainedImageDescriptor> sources)
    {
        Width = width;
        Height = height;
        RowPitchBytes = checked(width * 4);
        _pixels = pixels;
        _coverage = coverage;
        Sources = sources;
        CoveredPixelCount = coverage.Count(value => value);
    }

    /// <summary>Gets the target image width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the target image height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the tightly packed RGBA8 row pitch in bytes.</summary>
    public int RowPitchBytes { get; }

    /// <summary>Gets the number of target pixels covered by at least one input layer.</summary>
    public int CoveredPixelCount { get; }

    /// <summary>Gets whether every target pixel received a projected source sample.</summary>
    public bool IsComplete => CoveredPixelCount == checked(Width * Height);

    /// <summary>Gets source descriptors in the exact back-to-front order used for composition.</summary>
    public IReadOnlyList<VisualizerRetainedImageDescriptor> Sources { get; }

    /// <summary>Gets a read-only span containing one complete RGBA8 target row.</summary>
    public ReadOnlySpan<byte> GetRowBytes(int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        if (row >= Height)
            throw new ArgumentOutOfRangeException(nameof(row));
        return _pixels.AsSpan(checked(row * RowPitchBytes), RowPitchBytes);
    }

    /// <summary>Returns a defensive copy of the tightly packed RGBA8 target image.</summary>
    public byte[] CopyPixels() => (byte[])_pixels.Clone();

    /// <summary>Gets whether any input layer projected a source sample to the requested pixel.</summary>
    public bool IsCovered(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        if (x >= Width) throw new ArgumentOutOfRangeException(nameof(x));
        if (y >= Height) throw new ArgumentOutOfRangeException(nameof(y));
        return _coverage[checked(y * Width + x)];
    }
}

/// <summary>
/// CPU reference compositor for already-projected retained-image layers.
/// </summary>
/// <remarks>
/// Layers are sorted by ascending layer number; equal-layer entries retain caller order.
/// RGBA8 RGB channels are interpreted as sRGB and decoded to linear light for source-over
/// blending. Alpha is linear. The output is encoded back to sRGB. Per-layer depth selection
/// has already occurred during reprojection; this compositor does not invent cross-layer
/// depth ordering, parallax, scheduling, GPU residency, or presentation behavior.
/// </remarks>
public static class VisualizerRetainedImageCompositor
{
    /// <summary>
    /// Composes projected retained images into one target-sized RGBA8 image.
    /// All inputs must share target extent and observer revision.
    /// </summary>
    /// <param name="layers">Projected layers with explicit back-to-front layer numbers.</param>
    /// <returns>An immutable CPU reference image and the union of input coverage.</returns>
    public static VisualizerCompositedRetainedImage Composite(
        IEnumerable<VisualizerRetainedImageCompositionLayer> layers)
    {
        ArgumentNullException.ThrowIfNull(layers);
        var ordered = layers
            .Select((layer, index) => (Layer: layer, Index: index))
            .ToArray();
        if (ordered.Length == 0)
            throw new ArgumentException("At least one projected image layer is required.", nameof(layers));
        if (ordered.Any(item => item.Layer is null || item.Layer.Image is null))
            throw new ArgumentException("Composition layers and projected images cannot be null.", nameof(layers));

        var sorted = ordered
            .OrderBy(item => item.Layer.Layer)
            .ThenBy(item => item.Index)
            .ToArray();
        var first = sorted[0].Layer.Image;
        var width = first.Width;
        var height = first.Height;
        var observerRevision = first.SourceDescriptor.ObserverRevision;

        foreach (var item in sorted)
        {
            var image = item.Layer.Image;
            if (image.Width != width || image.Height != height)
                throw new ArgumentException(
                    "Every projected image layer must have the same target extent.", nameof(layers));
            if (image.SourceDescriptor.ObserverRevision != observerRevision)
                throw new ArgumentException(
                    "Every projected image layer must describe the same observer revision.", nameof(layers));
        }

        var rowPitch = checked(width * 4);
        var output = new byte[checked(rowPitch * height)];
        var coverage = new bool[checked(width * height)];
        var sources = new VisualizerRetainedImageDescriptor[sorted.Length];

        for (var layerIndex = 0; layerIndex < sorted.Length; layerIndex++)
        {
            var image = sorted[layerIndex].Layer.Image;
            sources[layerIndex] = image.SourceDescriptor;
            for (var y = 0; y < height; y++)
            {
                var sourceRow = image.GetRowBytes(y);
                for (var x = 0; x < width; x++)
                {
                    if (!image.Coverage.TryGetSourcePixelIndex(x, y, out _))
                        continue;

                    var pixelIndex = checked(y * width + x);
                    coverage[pixelIndex] = true;
                    var offset = checked(y * rowPitch + x * 4);
                    var sourceAlpha = sourceRow[x * 4 + 3] / 255d;
                    if (sourceAlpha <= 0d)
                        continue;

                    var destinationAlpha = output[offset + 3] / 255d;
                    var resultAlpha = sourceAlpha + destinationAlpha * (1d - sourceAlpha);
                    for (var channel = 0; channel < 3; channel++)
                    {
                        var sourceLinear = DecodeSrgb(sourceRow[x * 4 + channel] / 255d);
                        var destinationLinear = DecodeSrgb(output[offset + channel] / 255d);
                        var resultLinear = (sourceLinear * sourceAlpha +
                            destinationLinear * destinationAlpha * (1d - sourceAlpha)) / resultAlpha;
                        output[offset + channel] = EncodeSrgb(resultLinear);
                    }

                    output[offset + 3] = ToByte(resultAlpha);
                }
            }
        }

        return new VisualizerCompositedRetainedImage(
            width,
            height,
            output,
            coverage,
            Array.AsReadOnly(sources));
    }

    private static double DecodeSrgb(double encoded) =>
        encoded <= 0.04045d
            ? encoded / 12.92d
            : Math.Pow((encoded + 0.055d) / 1.055d, 2.4d);

    private static byte EncodeSrgb(double linear)
    {
        var bounded = Math.Clamp(linear, 0d, 1d);
        var encoded = bounded <= 0.0031308d
            ? bounded * 12.92d
            : 1.055d * Math.Pow(bounded, 1d / 2.4d) - 0.055d;
        return ToByte(encoded);
    }

    private static byte ToByte(double value) =>
        (byte)Math.Clamp((int)Math.Round(Math.Clamp(value, 0d, 1d) * 255d), 0, 255);
}
