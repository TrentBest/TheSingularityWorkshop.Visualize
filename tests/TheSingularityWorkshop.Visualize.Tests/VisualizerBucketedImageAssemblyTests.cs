using System.Numerics;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerBucketedImageAssemblyTests
{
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
}
