using System.Numerics;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerBucketedImageAssemblyTests
{
    [Fact]
    public void ImageComposition_LegacyIdentityAndLayerConstructorLeavesOptionalProvenanceUnassigned()
    {
        var composition = new VisualizerImageComposition(new VisualizerImageId(42), 7);

        Assert.Equal(42UL, composition.Image.Value);
        Assert.Equal(7, composition.Layer);
        Assert.Equal(0UL, composition.SourceBucket);
        Assert.Equal(0UL, composition.ContentRevision);
        Assert.Equal(0UL, composition.SourceRevision);
        Assert.Equal(0UL, composition.ObserverRevision);
        Assert.Equal(0, composition.PixelWidth);
        Assert.Equal(0, composition.PixelHeight);
    }

    [Fact]
    public void ImageFramePlanner_AcceptsCompositionWithMatchingPayloadProvenance()
    {
        var payload = CreatePayload(1, 10, 7);
        var store = new VisualizerRetainedImagePayloadStore();
        store.Set(payload);
        var composition = new VisualizerImageComposition(
            payload.Descriptor.Image,
            payload.Descriptor.SourceBucket,
            payload.Descriptor.ContentRevision,
            payload.Descriptor.SourceRevision,
            payload.Descriptor.ObserverRevision,
            payload.Descriptor.Width,
            payload.Descriptor.Height,
            layer: 0);
        var frame = new VisualizerFrame(
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [composition]);

        var plan = VisualizerImageFrameResourcePlanner.Plan(frame, store);

        Assert.True(plan.Compositions[0].Composition.HasProvenance);
        Assert.Same(payload, plan.Images[0].Snapshot);
    }

    [Fact]
    public void ImageFramePlanner_RejectsPartiallyPopulatedCompositionProvenance()
    {
        var payload = CreatePayload(1, 10, 7);
        var store = new VisualizerRetainedImagePayloadStore();
        store.Set(payload);
        var composition = new VisualizerImageComposition(payload.Descriptor.Image, 0)
        {
            SourceRevision = payload.Descriptor.SourceRevision
        };
        Assert.True(composition.HasProvenance);
        var frame = new VisualizerFrame(
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [composition]);

        var error = Assert.Throws<InvalidOperationException>(
            () => VisualizerImageFrameResourcePlanner.Plan(frame, store));

        Assert.Contains("provenance does not match", error.Message);
    }

    [Fact]
    public void ImageFramePlanner_RejectsCompositionWithStaleSourceProvenance()
    {
        var payload = CreatePayload(1, 10, 7);
        var store = new VisualizerRetainedImagePayloadStore();
        store.Set(payload);
        var composition = new VisualizerImageComposition(
            payload.Descriptor.Image,
            payload.Descriptor.SourceBucket,
            payload.Descriptor.ContentRevision,
            payload.Descriptor.SourceRevision + 1,
            payload.Descriptor.ObserverRevision,
            payload.Descriptor.Width,
            payload.Descriptor.Height,
            layer: 0);
        var frame = new VisualizerFrame(
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [composition]);

        var error = Assert.Throws<InvalidOperationException>(
            () => VisualizerImageFrameResourcePlanner.Plan(frame, store));

        Assert.Contains("provenance does not match", error.Message);
        Assert.Contains("source bucket, content/source/observer revisions", error.Message);
    }

    [Fact]
    public void ImageFramePlanner_ValidatesProvenanceOnRepeatedCompositionReferences()
    {
        var payload = CreatePayload(1, 10, 7);
        var store = new VisualizerRetainedImagePayloadStore();
        store.Set(payload);
        var current = new VisualizerImageComposition(
            payload.Descriptor.Image,
            payload.Descriptor.SourceBucket,
            payload.Descriptor.ContentRevision,
            payload.Descriptor.SourceRevision,
            payload.Descriptor.ObserverRevision,
            payload.Descriptor.Width,
            payload.Descriptor.Height,
            layer: 0);
        var stale = new VisualizerImageComposition(
            payload.Descriptor.Image,
            payload.Descriptor.SourceBucket,
            payload.Descriptor.ContentRevision,
            payload.Descriptor.SourceRevision + 1,
            payload.Descriptor.ObserverRevision,
            payload.Descriptor.Width,
            payload.Descriptor.Height,
            layer: 1);
        var frame = new VisualizerFrame(
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [current, stale]);

        var error = Assert.Throws<InvalidOperationException>(
            () => VisualizerImageFrameResourcePlanner.Plan(frame, store));

        Assert.Contains("Image composition 1 provenance does not match", error.Message);
    }

    [Fact]
    public void ImageFramePlanner_PlansOneThousandBucketContributionsAndDeduplicatesRepeatedComposition()
    {
        const int imageCount = 1_000;
        const int bucketCount = 10;
        var store = new VisualizerRetainedImagePayloadStore();
        var compositions = new List<VisualizerImageComposition>(imageCount + 100);

        for (var index = 1; index <= imageCount; index++)
        {
            var imageId = new VisualizerImageId((ulong)index);
            var sourceBucket = (ulong)(((index - 1) % bucketCount) + 1);
            var descriptor = new VisualizerRetainedImageDescriptor(
                imageId,
                sourceBucket,
                contentRevision: 1,
                sourceRevision: (ulong)(100 + index),
                observerRevision: 7,
                width: 1,
                height: 1);
            store.Set(new VisualizerRetainedImagePayload(
                descriptor,
                VisualizerImagePixelFormat.Rgba8Srgb,
                rowPitchBytes: 4,
                new byte[] { (byte)index, 2, 3, 255 }));
            compositions.Add(new VisualizerImageComposition(imageId, index));
        }

        // Reuse the first 100 retained resources at later composition layers.
        for (var index = 1; index <= 100; index++)
            compositions.Add(new VisualizerImageComposition(new VisualizerImageId((ulong)index), imageCount + index));

        var frame = new VisualizerFrame(
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            compositions);

        var plan = VisualizerImageFrameResourcePlanner.Plan(frame, store);

        Assert.Equal(imageCount, plan.Images.Count);
        Assert.Equal(imageCount + 100, plan.Compositions.Count);
        Assert.Equal(Enumerable.Range(1, imageCount).Select(value => (ulong)value),
            plan.Images.Select(image => image.Id.Value));
        Assert.Equal(Enumerable.Range(1, bucketCount).Select(value => (ulong)value),
            plan.Images.Select(image => image.Snapshot.Descriptor.SourceBucket).Distinct().Order());
        Assert.All(
            Enumerable.Range(1, bucketCount).Select(bucket =>
                plan.Images.Count(image => image.Snapshot.Descriptor.SourceBucket == (ulong)bucket)),
            count => Assert.Equal(imageCount / bucketCount, count));
        Assert.Equal(
            Enumerable.Range(0, 100).Select(index => index),
            plan.Compositions.Skip(imageCount).Select(item => item.ImageResourceIndex));
    }

    [Fact]
    public void ImageFramePlanner_RejectsCompositionsFromDifferentObserverRevisions()
    {
        var store = new VisualizerRetainedImagePayloadStore();
        store.Set(new VisualizerRetainedImagePayload(
            new VisualizerRetainedImageDescriptor(
                new VisualizerImageId(1), 10, 1, 100, 7, 1, 1),
            VisualizerImagePixelFormat.Rgba8Srgb,
            rowPitchBytes: 4,
            new byte[] { 1, 2, 3, 255 }));
        store.Set(new VisualizerRetainedImagePayload(
            new VisualizerRetainedImageDescriptor(
                new VisualizerImageId(2), 11, 1, 200, 8, 1, 1),
            VisualizerImagePixelFormat.Rgba8Srgb,
            rowPitchBytes: 4,
            new byte[] { 4, 5, 6, 255 }));

        var frame = new VisualizerFrame(
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [
                new VisualizerImageComposition(new VisualizerImageId(1), 0),
                new VisualizerImageComposition(new VisualizerImageId(2), 1)
            ]);

        var error = Assert.Throws<InvalidOperationException>(
            () => VisualizerImageFrameResourcePlanner.Plan(frame, store));

        Assert.Contains("observer revision 8", error.Message);
        Assert.Contains("observer revision 7", error.Message);
        Assert.Contains("coherent image frame", error.Message);
    }


    [Fact]
    public void ImageFramePlanner_UsesOneAtomicSnapshotForAllDistinctImages()
    {
        var first = CreatePayload(1, 10, 7);
        var second = CreatePayload(2, 11, 7);
        var provider = new SnapshotOnlyImageProvider(new Dictionary<VisualizerImageId, VisualizerRetainedImagePayload>
        {
            [first.Descriptor.Image] = first,
            [second.Descriptor.Image] = second
        });
        var frame = new VisualizerFrame(
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [
                new VisualizerImageComposition(first.Descriptor.Image, 0),
                new VisualizerImageComposition(second.Descriptor.Image, 1),
                new VisualizerImageComposition(first.Descriptor.Image, 2)
            ]);

        var plan = VisualizerImageFrameResourcePlanner.Plan(frame, provider);

        Assert.Equal(1, provider.SnapshotCalls);
        Assert.Equal(0, provider.IndividualReads);
        Assert.Equal(new[] { first.Descriptor.Image, second.Descriptor.Image }, provider.RequestedImages);
        Assert.Equal(2, plan.Images.Count);
        Assert.Equal(new[] { 0, 1, 0 }, plan.Compositions.Select(item => item.ImageResourceIndex));
    }

    private static VisualizerRetainedImagePayload CreatePayload(ulong id, ulong bucket, ulong observerRevision) =>
        new(
            new VisualizerRetainedImageDescriptor(new VisualizerImageId(id), bucket, 1, id, observerRevision, 1, 1),
            VisualizerImagePixelFormat.Rgba8Srgb,
            4,
            new byte[] { (byte)id, 2, 3, 255 });

    private sealed class SnapshotOnlyImageProvider(
        IReadOnlyDictionary<VisualizerImageId, VisualizerRetainedImagePayload> images)
        : IVisualizerImageFrameSnapshotProvider
    {
        public int SnapshotCalls { get; private set; }
        public int IndividualReads { get; private set; }
        public IReadOnlyList<VisualizerImageId> RequestedImages { get; private set; } = [];

        public IReadOnlyDictionary<VisualizerImageId, VisualizerRetainedImagePayload> GetImageSnapshot(
            IReadOnlyCollection<VisualizerImageId> requested)
        {
            SnapshotCalls++;
            RequestedImages = requested.ToArray();
            return images.Where(pair => requested.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        public bool TryGetImage(VisualizerImageId id, out VisualizerRetainedImagePayload? image)
        {
            IndividualReads++;
            return images.TryGetValue(id, out image);
        }
    }
}
