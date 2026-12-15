using System.Numerics;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerRetainedImagePayloadTests
{
    [Fact]
    public void Payload_DefensivelyCopiesPixelsAndExposesActiveRowsWithoutPadding()
    {
        var descriptor = Descriptor(1, contentRevision: 1, width: 2, height: 2);
        var pixels = Enumerable.Range(0, 24).Select(value => (byte)value).ToArray();
        var payload = new VisualizerRetainedImagePayload(
            descriptor,
            VisualizerImagePixelFormat.Rgba8Srgb,
            rowPitchBytes: 12,
            pixels);

        pixels[0] = 255;
        var copied = payload.CopyPixels();
        copied[1] = 255;

        Assert.Equal((byte)0, payload.GetRowBytes(0)[0]);
        Assert.Equal((byte)1, payload.GetRowBytes(0)[1]);
        Assert.Equal(8, payload.GetRowBytes(0).Length);
        Assert.Equal((byte)12, payload.GetRowBytes(1)[0]);
        Assert.Equal((byte)0, payload.CopyPixels()[0]);
    }

    [Fact]
    public void Store_AppliesBoundedPatchCopyOnWriteAndAdvancesContentRevision()
    {
        var store = new VisualizerRetainedImagePayloadStore();
        var original = new VisualizerRetainedImagePayload(
            Descriptor(1, contentRevision: 1, width: 2, height: 2),
            VisualizerImagePixelFormat.Rgba8Srgb,
            rowPitchBytes: 12,
            Enumerable.Repeat((byte)0, 24).ToArray());
        store.Set(original);

        var nextDescriptor = Descriptor(1, contentRevision: 2, width: 2, height: 2);
        var patch = new byte[]
        {
            10, 11, 12, 13,
            20, 21, 22, 23
        };

        Assert.True(store.TryApplyPatch(
            nextDescriptor,
            baseContentRevision: 1,
            new VisualizerImageRectangle(1, 0, 1, 2),
            patchRowPitchBytes: 4,
            VisualizerImagePixelFormat.Rgba8Srgb,
            patch,
            out var updated));

        Assert.NotNull(updated);
        Assert.Equal((ulong)2, updated.Descriptor.ContentRevision);
        Assert.Equal(new byte[] { 0, 0, 0, 0, 10, 11, 12, 13 },
            updated.GetRowBytes(0).ToArray());
        Assert.Equal(new byte[] { 0, 0, 0, 0, 20, 21, 22, 23 },
            updated.GetRowBytes(1).ToArray());
        Assert.All(original.GetRowBytes(0).ToArray(), value => Assert.Equal((byte)0, value));
        Assert.Equal((byte)0, updated.CopyPixels()[8]);
    }

    [Fact]
    public void Store_RejectsMissingImagesAndStaleBaseRevisionsWithoutMutation()
    {
        var store = new VisualizerRetainedImagePayloadStore();
        var descriptor = Descriptor(1, contentRevision: 2, width: 1, height: 1);
        var payload = new VisualizerRetainedImagePayload(
            descriptor,
            VisualizerImagePixelFormat.Rgba8Srgb,
            rowPitchBytes: 4,
            [1, 2, 3, 4]);
        store.Set(payload);

        Assert.False(store.TryApplyPatch(
            Descriptor(2, contentRevision: 1, width: 1, height: 1),
            baseContentRevision: 0,
            new VisualizerImageRectangle(0, 0, 1, 1),
            4,
            VisualizerImagePixelFormat.Rgba8Srgb,
            [5, 6, 7, 8],
            out var missing));
        Assert.Null(missing);

        Assert.False(store.TryApplyPatch(
            Descriptor(1, contentRevision: 3, width: 1, height: 1),
            baseContentRevision: 1,
            new VisualizerImageRectangle(0, 0, 1, 1),
            4,
            VisualizerImagePixelFormat.Rgba8Srgb,
            [5, 6, 7, 8],
            out var stale));
        Assert.Null(stale);
        Assert.True(store.TryGetImage(new VisualizerImageId(1), out var current));
        Assert.Same(payload, current);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, current!.CopyPixels());
    }

    [Fact]
    public void Store_RejectsDirtyRectanglesOutsideImageAndMismatchedFormats()
    {
        var store = new VisualizerRetainedImagePayloadStore();
        store.Set(new VisualizerRetainedImagePayload(
            Descriptor(1, contentRevision: 1, width: 2, height: 2),
            VisualizerImagePixelFormat.Rgba8Srgb,
            8,
            new byte[16]));

        Assert.Throws<ArgumentOutOfRangeException>(() => store.TryApplyPatch(
            Descriptor(1, contentRevision: 2, width: 2, height: 2),
            1,
            new VisualizerImageRectangle(1, 1, 2, 1),
            8,
            VisualizerImagePixelFormat.Rgba8Srgb,
            new byte[8],
            out _));

        Assert.Throws<ArgumentOutOfRangeException>(() => store.TryApplyPatch(
            Descriptor(1, contentRevision: 2, width: 2, height: 2),
            1,
            new VisualizerImageRectangle(0, 0, 1, 1),
            4,
            (VisualizerImagePixelFormat)999,
            new byte[4],
            out _));
    }

    [Fact]
    public void ImageFramePlanner_DeduplicatesPayloadsAndPreservesCompositionOrder()
    {
        var store = new VisualizerRetainedImagePayloadStore();
        store.Set(Payload(1));
        store.Set(Payload(2));
        var frame = new VisualizerFrame(
            View(),
            [],
            [
                new VisualizerImageComposition(new VisualizerImageId(1), 10),
                new VisualizerImageComposition(new VisualizerImageId(2), 20),
                new VisualizerImageComposition(new VisualizerImageId(1), 30)
            ]);

        var plan = VisualizerImageFrameResourcePlanner.Plan(frame, store);

        Assert.Equal(new ulong[] { 1, 2 }, plan.Images.Select(image => image.Id.Value));
        Assert.Equal(new[] { 0, 1, 0 }, plan.Compositions.Select(item => item.ImageResourceIndex));
        Assert.Equal(new[] { 10, 20, 30 }, plan.Compositions.Select(item => item.Composition.Layer));
        Assert.Equal((ulong)1, plan.Images[0].ContentRevision);
    }

    [Fact]
    public void ImageFramePlanner_RejectsMissingPayload()
    {
        var frame = new VisualizerFrame(
            View(),
            [],
            [new VisualizerImageComposition(new VisualizerImageId(9), 0)]);

        var error = Assert.Throws<InvalidOperationException>(
            () => VisualizerImageFrameResourcePlanner.Plan(
                frame,
                new VisualizerRetainedImagePayloadStore()));

        Assert.Contains("missing retained-image payload 9", error.Message);
    }

    [Fact]
    public void Store_ImageSnapshotRetainsOneImmutableGenerationAcrossLaterUpdates()
    {
        var store = new VisualizerRetainedImagePayloadStore();
        var first = Payload(1);
        var second = Payload(2);
        store.Set(first);
        store.Set(second);

        var snapshot = store.GetImageSnapshot(
        [
            first.Descriptor.Image,
            second.Descriptor.Image,
            first.Descriptor.Image,
            new VisualizerImageId(99)
        ]);

        Assert.Equal(2, snapshot.Count);
        Assert.Same(first, snapshot[first.Descriptor.Image]);
        Assert.Same(second, snapshot[second.Descriptor.Image]);
        Assert.False(snapshot.ContainsKey(new VisualizerImageId(99)));

        var patchedDescriptor = Descriptor(1, contentRevision: 2, width: 1, height: 1);
        Assert.True(store.TryApplyPatch(
            patchedDescriptor,
            baseContentRevision: 1,
            new VisualizerImageRectangle(0, 0, 1, 1),
            patchRowPitchBytes: 4,
            VisualizerImagePixelFormat.Rgba8Srgb,
            [9, 8, 7, 255],
            out var patched));
        var replacement = new VisualizerRetainedImagePayload(
            Descriptor(2, contentRevision: 2, width: 1, height: 1),
            VisualizerImagePixelFormat.Rgba8Srgb,
            4,
            [6, 5, 4, 255]);
        store.Set(replacement);

        Assert.NotNull(patched);
        Assert.Equal((ulong)1, snapshot[first.Descriptor.Image].Descriptor.ContentRevision);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, snapshot[first.Descriptor.Image].CopyPixels());
        Assert.Equal((ulong)1, snapshot[second.Descriptor.Image].Descriptor.ContentRevision);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, snapshot[second.Descriptor.Image].CopyPixels());
        Assert.Same(patched, Assert.IsType<VisualizerRetainedImagePayload>(
            GetCurrent(store, first.Descriptor.Image)));
        Assert.Same(replacement, GetCurrent(store, second.Descriptor.Image));
    }

    private static VisualizerRetainedImagePayload GetCurrent(
        VisualizerRetainedImagePayloadStore store,
        VisualizerImageId id)
    {
        Assert.True(store.TryGetImage(id, out var current));
        return Assert.IsType<VisualizerRetainedImagePayload>(current);
    }

    [Fact]
    public void Payload_RejectsInvalidRowPitchAndPayloadLength()
    {
        var descriptor = Descriptor(1, 1, 2, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VisualizerRetainedImagePayload(
                descriptor, VisualizerImagePixelFormat.Rgba8Srgb, 7, new byte[16]));
        Assert.Throws<ArgumentException>(() =>
            new VisualizerRetainedImagePayload(
                descriptor, VisualizerImagePixelFormat.Rgba8Srgb, 8, new byte[15]));
    }

    private static VisualizerRetainedImagePayload Payload(ulong image) =>
        new(
            Descriptor(image, contentRevision: 1, width: 1, height: 1),
            VisualizerImagePixelFormat.Rgba8Srgb,
            4,
            [1, 2, 3, 4]);

    private static VisualizerRetainedImageDescriptor Descriptor(
        ulong image, ulong contentRevision, int width, int height) =>
        new(new VisualizerImageId(image), sourceBucket: 99, contentRevision,
            sourceRevision: 1, observerRevision: 1, width, height);

    private static VisualizerView View() =>
        new(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity);
}
