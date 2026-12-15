using System.Numerics;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerRetainedImageCompositorTests
{
    [Fact]
    public void Composite_SortsLayersBackToFrontAndUsesTopOpaquePixel()
    {
        var back = Projected(1, [255, 0, 0, 255]);
        var front = Projected(2, [0, 0, 255, 255]);

        var result = VisualizerRetainedImageCompositor.Composite(
        [
            new(front, 20),
            new(back, 10)
        ]);

        Assert.Equal(new byte[] { 0, 0, 255, 255 }, result.CopyPixels());
        Assert.Equal(new ulong[] { 1, 2 }, result.Sources.Select(source => source.Image.Value));
    }

    [Fact]
    public void Composite_PreservesDestinationWhenFrontLayerIsTransparent()
    {
        var back = Projected(1, [12, 34, 56, 255]);
        var transparent = Projected(2, [255, 0, 0, 0]);

        var result = VisualizerRetainedImageCompositor.Composite(
        [
            new(back, 0),
            new(transparent, 1)
        ]);

        Assert.Equal(new byte[] { 12, 34, 56, 255 }, result.CopyPixels());
    }

    [Fact]
    public void Composite_BlendsSrgbColorInLinearLight()
    {
        var black = Projected(1, [0, 0, 0, 255]);
        var halfWhite = Projected(2, [255, 255, 255, 128]);

        var result = VisualizerRetainedImageCompositor.Composite(
        [
            new(black, 0),
            new(halfWhite, 1)
        ]);

        Assert.Equal(new byte[] { 188, 188, 188, 255 }, result.CopyPixels());
    }

    [Fact]
    public void Composite_UsesCallerOrderForEqualLayers()
    {
        var first = Projected(1, [255, 0, 0, 255]);
        var second = Projected(2, [0, 255, 0, 255]);

        var result = VisualizerRetainedImageCompositor.Composite(
        [
            new(first, 5),
            new(second, 5)
        ]);

        Assert.Equal(new byte[] { 0, 255, 0, 255 }, result.CopyPixels());
        Assert.Equal(new ulong[] { 1, 2 }, result.Sources.Select(source => source.Image.Value));
    }

    [Fact]
    public void Composite_UnionsCoverageAndPreservesDisoccludedPixels()
    {
        var left = ProjectedHalf(1, left: true, [255, 0, 0, 255, 0, 0, 0, 0]);
        var right = ProjectedHalf(2, left: false, [0, 0, 0, 0, 0, 0, 255, 255]);

        var result = VisualizerRetainedImageCompositor.Composite(
        [
            new(left, 0),
            new(right, 1)
        ]);

        Assert.True(result.IsComplete);
        Assert.Equal(2, result.CoveredPixelCount);
        Assert.True(result.IsCovered(0, 0));
        Assert.True(result.IsCovered(1, 0));
        Assert.Equal(new byte[] { 255, 0, 0, 255, 0, 0, 255, 255 }, result.CopyPixels());
    }

    [Fact]
    public void Composite_RejectsDifferentTargetExtentsAndObserverRevisions()
    {
        var onePixel = Projected(1, [1, 2, 3, 255]);
        var twoPixels = ProjectedHalf(2, left: true, [1, 2, 3, 255, 0, 0, 0, 0]);
        var otherObserver = Projected(3, [1, 2, 3, 255], observerRevision: 2);

        Assert.Throws<ArgumentException>(() => VisualizerRetainedImageCompositor.Composite(
            [new(onePixel, 0), new(twoPixels, 1)]));
        Assert.Throws<ArgumentException>(() => VisualizerRetainedImageCompositor.Composite(
            [new(onePixel, 0), new(otherObserver, 1)]));
    }

    [Fact]
    public void Composite_RejectsEmptyInputAndReturnsDefensivePixelCopies()
    {
        Assert.Throws<ArgumentException>(() =>
            VisualizerRetainedImageCompositor.Composite([]));

        var result = VisualizerRetainedImageCompositor.Composite(
            [new(Projected(1, [10, 20, 30, 255]), 0)]);
        var copy = result.CopyPixels();
        copy[0] = 255;

        Assert.Equal((byte)10, result.GetRowBytes(0)[0]);
    }

    private static VisualizerReprojectedImage Projected(
        ulong image,
        byte[] pixels,
        ulong observerRevision = 1)
    {
        var descriptor = Descriptor(image, 1, 1, observerRevision);
        var payload = new VisualizerRetainedImagePayload(
            descriptor, VisualizerImagePixelFormat.Rgba8Srgb, 4, pixels);
        var coverage = new VisualizerRetainedImageCoverage(
            1, 1, [new(true, Vector3.Zero)]);
        return VisualizerRetainedImageReprojector.Reproject(
            payload, coverage, Matrix4x4.Identity, Matrix4x4.Identity, 1, 1);
    }

    private static VisualizerReprojectedImage ProjectedHalf(
        ulong image,
        bool left,
        byte[] pixels)
    {
        var descriptor = Descriptor(image, 2, 1, 1);
        var payload = new VisualizerRetainedImagePayload(
            descriptor, VisualizerImagePixelFormat.Rgba8Srgb, 8, pixels);
        var coverage = new VisualizerRetainedImageCoverage(2, 1,
        [
            new(left, new Vector3(-0.5f, 0f, 0.5f)),
            new(!left, new Vector3(0.5f, 0f, 0.5f))
        ]);
        return VisualizerRetainedImageReprojector.Reproject(
            payload, coverage, Matrix4x4.Identity, Matrix4x4.Identity, 2, 1);
    }

    private static VisualizerRetainedImageDescriptor Descriptor(
        ulong image,
        int width,
        int height,
        ulong observerRevision) =>
        new(new VisualizerImageId(image), sourceBucket: image + 100,
            contentRevision: 1, sourceRevision: 1, observerRevision, width, height);
}
