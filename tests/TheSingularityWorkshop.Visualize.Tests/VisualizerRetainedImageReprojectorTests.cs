using System.Numerics;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerRetainedImageReprojectorTests
{
    [Fact]
    public void Reproject_IdentityViewCopiesSourcePixelsWithoutChangingBytes()
    {
        var source = Payload(
            width: 2,
            height: 1,
            pixels: [10, 20, 30, 255, 40, 50, 60, 255]);
        var coverage = new VisualizerRetainedImageCoverage(2, 1,
        [
            new(true, new Vector3(-0.5f, 0f, 0.5f)),
            new(true, new Vector3(0.5f, 0f, 0.5f))
        ]);

        var result = VisualizerRetainedImageReprojector.Reproject(
            source, coverage, Matrix4x4.Identity, Matrix4x4.Identity, 2, 1);

        Assert.True(result.IsComplete);
        Assert.Equal(2, result.CoveredPixelCount);
        Assert.Equal(source.CopyPixels(), result.CopyPixels());
        Assert.Equal(source.Descriptor, result.SourceDescriptor);
    }

    [Fact]
    public void Reproject_PreservesDisocclusionAsTransparentTargetPixels()
    {
        var source = Payload(
            width: 2,
            height: 1,
            pixels: [10, 20, 30, 255, 40, 50, 60, 255]);
        var coverage = new VisualizerRetainedImageCoverage(2, 1,
        [
            new(true, new Vector3(-0.5f, 0f, 0.5f)),
            new(true, new Vector3(0.5f, 0f, 0.5f))
        ]);

        var result = VisualizerRetainedImageReprojector.Reproject(
            source, coverage, Matrix4x4.CreateTranslation(-1f, 0f, 0f), Matrix4x4.Identity, 2, 1);

        Assert.False(result.IsComplete);
        Assert.Equal(1, result.CoveredPixelCount);
        Assert.Equal(new byte[] { 10, 20, 30, 255, 0, 0, 0, 0 }, result.CopyPixels());
        Assert.False(result.Coverage.TryGetSourcePixelIndex(1, 0, out _));
    }

    [Fact]
    public void Reproject_UsesNearestDepthSampleWhenPixelsOverlap()
    {
        var source = Payload(
            width: 2,
            height: 1,
            pixels: [10, 20, 30, 255, 90, 80, 70, 255]);
        var coverage = new VisualizerRetainedImageCoverage(2, 1,
        [
            new(true, new Vector3(0f, 0f, 0.8f)),
            new(true, new Vector3(0f, 0f, 0.2f))
        ]);

        var result = VisualizerRetainedImageReprojector.Reproject(
            source, coverage, Matrix4x4.Identity, Matrix4x4.Identity, 1, 1);

        Assert.True(result.IsComplete);
        Assert.Equal(new byte[] { 90, 80, 70, 255 }, result.CopyPixels());
        Assert.True(result.Coverage.TryGetSourcePixelIndex(0, 0, out var sourceIndex));
        Assert.Equal(1, sourceIndex);
    }

    [Fact]
    public void Reproject_UsesSourceRowPitchAndDoesNotMutateSourcePayload()
    {
        var source = new VisualizerRetainedImagePayload(
            Descriptor(2, 2, 1),
            VisualizerImagePixelFormat.Rgba8Srgb,
            rowPitchBytes: 12,
            pixels:
            [
                1, 2, 3, 255, 4, 5, 6, 255, 99, 99, 99, 99,
                7, 8, 9, 255, 10, 11, 12, 255, 88, 88, 88, 88
            ]);
        var original = source.CopyPixels();
        var coverage = new VisualizerRetainedImageCoverage(2, 2,
        [
            new(true, new Vector3(-0.5f, 0.5f, 0.5f)),
            new(true, new Vector3(0.5f, 0.5f, 0.5f)),
            new(true, new Vector3(-0.5f, -0.5f, 0.5f)),
            new(true, new Vector3(0.5f, -0.5f, 0.5f))
        ]);

        var result = VisualizerRetainedImageReprojector.Reproject(
            source, coverage, Matrix4x4.Identity, Matrix4x4.Identity, 2, 2);

        Assert.Equal(
            new byte[]
            {
                1, 2, 3, 255, 4, 5, 6, 255,
                7, 8, 9, 255, 10, 11, 12, 255
            },
            result.CopyPixels());
        Assert.Equal(original, source.CopyPixels());
        Assert.Equal(8, result.RowPitchBytes);
    }

    [Fact]
    public void Reproject_RejectsCoverageForDifferentSourceExtent()
    {
        var source = Payload(2, 1, [1, 2, 3, 255, 4, 5, 6, 255]);
        var coverage = new VisualizerRetainedImageCoverage(1, 2,
        [
            new(true, Vector3.Zero),
            new(true, Vector3.UnitX)
        ]);

        Assert.Throws<ArgumentException>(() => VisualizerRetainedImageReprojector.Reproject(
            source, coverage, Matrix4x4.Identity, Matrix4x4.Identity, 2, 1));
    }

    private static VisualizerRetainedImagePayload Payload(int width, int height, byte[] pixels) =>
        new(Descriptor(width, height, 1), VisualizerImagePixelFormat.Rgba8Srgb,
            checked(width * 4), pixels);

    private static VisualizerRetainedImageDescriptor Descriptor(int width, int height, ulong image) =>
        new(new VisualizerImageId(image), sourceBucket: 42, contentRevision: 1,
            sourceRevision: 1, observerRevision: 1, width, height);
}
