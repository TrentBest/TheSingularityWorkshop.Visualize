using System.Numerics;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class RendererFrameAdapterTests
{
    [Fact]
    public void IdentityMapper_PreservesValidNumericIdentity()
    {
        var mapped = new IdentityRendererResourceIdMapper().Map(new RenderResourceId(42));

        Assert.Equal(42UL, mapped.Value);
        Assert.True(mapped.IsValid);
    }

    [Fact]
    public void IdentityMapper_RejectsInvalidSourceId()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new IdentityRendererResourceIdMapper().Map(default));
    }

    [Fact]
    public void IdentityImageMapper_RejectsInvalidSourceId()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new IdentityRendererImageIdMapper().Map(default));
    }

    [Fact]
    public void Adapt_PreservesViewCommandOrderResourcesAndRepresentation()
    {
        var viewMatrix = Matrix4x4.CreateTranslation(1, 2, 3);
        var projectionMatrix = Matrix4x4.CreateScale(4, 5, 6);
        var worldMatrix = Matrix4x4.CreateTranslation(7, 8, 9);
        var source = new RenderFrame(
            new RenderView(new Vector3(10, 11, 12), viewMatrix, projectionMatrix),
            [
                new RenderDrawCommand(
                    new RenderResourceId(101),
                    new RenderResourceId(202),
                    worldMatrix,
                    indexCount: 36,
                    firstIndex: 6,
                    baseVertex: 3,
                    RendererRepresentation.Interactive,
                    new RenderResourceId(303),
                    instanceCount: 8,
                    firstInstance: 2,
                    entity: new RenderEntityId(777),
                    partId: new RenderEntityPartId(888)),
                new RenderDrawCommand(
                    new RenderResourceId(104),
                    new RenderResourceId(205),
                    Matrix4x4.Identity,
                    indexCount: 3,
                    firstIndex: 0,
                    baseVertex: 0,
                    RendererRepresentation.Distant)
            ]);

        var actual = new RendererFrameAdapter().Adapt(source);

        Assert.Equal(source.View.ObserverPosition, actual.View.ObserverPosition);
        Assert.Equal(viewMatrix, actual.View.View);
        Assert.Equal(projectionMatrix, actual.View.Projection);
        Assert.Equal(2, actual.Commands.Count);

        var first = actual.Commands[0];
        Assert.Equal(101UL, first.Geometry.Value);
        Assert.Equal(202UL, first.Material.Value);
        Assert.Equal(worldMatrix, first.WorldTransform);
        Assert.Equal(36, first.IndexCount);
        Assert.Equal(6, first.FirstIndex);
        Assert.Equal(3, first.BaseVertex);
        Assert.Equal(VisualizerRepresentation.Interactive, first.Representation);
        Assert.Equal(303UL, first.Instances.Value);
        Assert.Equal(8, first.InstanceCount);
        Assert.Equal(2, first.FirstInstance);
        Assert.Equal(777UL, first.Entity.Value);
        Assert.Equal(888UL, first.PartId.Value);
        Assert.True(first.PartId.IsValid);
        Assert.True(first.Entity.IsValid);

        var second = actual.Commands[1];
        Assert.Equal(104UL, second.Geometry.Value);
        Assert.Equal(205UL, second.Material.Value);
        Assert.Equal(VisualizerRepresentation.Distant, second.Representation);
        Assert.False(second.Instances.IsValid);
        Assert.Equal(1, second.InstanceCount);
        Assert.Equal(0, second.FirstInstance);
        Assert.False(second.Entity.IsValid);
        Assert.False(second.PartId.IsValid);
    }

    [Fact]
    public void Adapt_UsesHostMappingForIndependentResourceNamespaces()
    {
        var source = CreateSingleCommandFrame();
        var adapter = new RendererFrameAdapter(new OffsetResourceIdMapper(10_000));

        var actual = adapter.Adapt(source).Commands[0];

        Assert.Equal(10_001UL, actual.Geometry.Value);
        Assert.Equal(10_002UL, actual.Material.Value);
        Assert.Equal(10_003UL, actual.Instances.Value);
        Assert.Equal(777UL, actual.Entity.Value);
    }

    [Fact]
    public void Adapt_RejectsInvalidMappedResourceId()
    {
        var adapter = new RendererFrameAdapter(new InvalidResourceIdMapper());

        var error = Assert.Throws<InvalidOperationException>(
            () => adapter.Adapt(CreateSingleCommandFrame()));

        Assert.Contains("invalid Visualize ID", error.Message);
        Assert.Contains("Geometry", error.Message);
    }

    [Fact]
    public void Constructor_RejectsNullMapper()
    {
        Assert.Throws<ArgumentNullException>(() => new RendererFrameAdapter(null!));
    }

    [Fact]
    public void Constructor_RejectsNullImageMapper()
    {
        Assert.Throws<ArgumentNullException>(
            () => new RendererFrameAdapter(new IdentityRendererResourceIdMapper(), null!));
    }

    [Fact]
    public void Adapt_RejectsInvalidMappedImageId()
    {
        var source = new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [new RenderImageComposition(new RenderImageId(5), 2, 3, 4, 6, 16, 16, 0)]);
        var adapter = new RendererFrameAdapter(
            new IdentityRendererResourceIdMapper(),
            new InvalidImageIdMapper());

        var error = Assert.Throws<InvalidOperationException>(() => adapter.Adapt(source));

        Assert.Contains("invalid Visualize ID", error.Message);
        Assert.Contains("source ID 5", error.Message);
    }

    [Fact]
    public void RenderDrawCommand_RejectsUndefinedRendererRepresentation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RenderDrawCommand(
                new RenderResourceId(1),
                new RenderResourceId(2),
                Matrix4x4.Identity,
                3,
                0,
                0,
                (RendererRepresentation)99));
    }

    [Fact]
    public void AdaptWithProvenance_PreservesRendererSourceIdentityAndRevisionBesideVisualizerFrame()
    {
        var source = new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [
                new RenderDrawCommand(
                    new RenderResourceId(1),
                    new RenderResourceId(2),
                    Matrix4x4.Identity,
                    3,
                    0,
                    0,
                    RendererRepresentation.Near,
                    entity: new RenderEntityId(777))
            ],
            "capsule-clinic-session",
            42,
            "revision:42:source-snapshot");

        var actual = new RendererFrameAdapter().AdaptWithProvenance(source);

        Assert.True(actual.HasSourceProvenance);
        Assert.Equal("capsule-clinic-session", actual.SourceId);
        Assert.Equal(42, actual.SourceRevision);
        Assert.Equal("revision:42:source-snapshot", actual.SourceRevisionId);
        Assert.Single(actual.Frame.Commands);
        Assert.Equal(777UL, actual.Frame.Commands[0].Entity.Value);
    }

    [Fact]
    public void AdaptWithProvenance_LeavesUnprovenancedFramesExplicitlyUnprovenanced()
    {
        var actual = new RendererFrameAdapter().AdaptWithProvenance(CreateSingleCommandFrame());

        Assert.False(actual.HasSourceProvenance);
        Assert.Null(actual.SourceId);
        Assert.Equal(0, actual.SourceRevision);
        Assert.Null(actual.SourceRevisionId);
        Assert.Single(actual.Frame.Commands);
    }

    [Fact]
    public void Adapt_PreservesPartIdentityAndRetainedImageProvenanceWithIndependentImageMapping()
    {
        var source = new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [
                new RenderDrawCommand(
                    new RenderResourceId(1),
                    new RenderResourceId(2),
                    Matrix4x4.Identity,
                    3,
                    0,
                    0,
                    RendererRepresentation.Near,
                    entity: new RenderEntityId(77),
                    partId: new RenderEntityPartId(88))
            ],
            "laboratory-specimen",
            12,
            [new RenderImageComposition(new RenderImageId(501), 9, 10, 12, 4, 1920, 1080, 2)],
            "specimen-revision:12");

        var adapter = new RendererFrameAdapter(
            new OffsetResourceIdMapper(1000),
            new OffsetImageIdMapper(2000));
        var actual = adapter.AdaptWithProvenance(source);

        Assert.Equal(88UL, actual.Frame.Commands[0].PartId.Value);
        Assert.Equal(77UL, actual.Frame.Commands[0].Entity.Value);
        var image = Assert.Single(actual.Frame.ImageCompositions);
        Assert.Equal(2501UL, image.Image.Value);
        Assert.Equal((ulong)9, image.SourceBucket);
        Assert.Equal((ulong)10, image.ContentRevision);
        Assert.Equal((ulong)12, image.SourceRevision);
        Assert.Equal((ulong)4, image.ObserverRevision);
        Assert.Equal(1920, image.PixelWidth);
        Assert.Equal(1080, image.PixelHeight);
        Assert.Equal(2, image.Layer);
        Assert.Equal("laboratory-specimen", actual.SourceId);
        Assert.Equal(12, actual.SourceRevision);
        Assert.Equal("specimen-revision:12", actual.SourceRevisionId);
    }

    [Fact]
    public void Adapt_RejectsInvalidMappedRetainedImageId()
    {
        var source = new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [],
            [new RenderImageComposition(new RenderImageId(501), 9, 10, 12, 4, 1920, 1080, 2)]);
        var adapter = new RendererFrameAdapter(
            new IdentityRendererResourceIdMapper(),
            new InvalidImageIdMapper());

        var error = Assert.Throws<InvalidOperationException>(() => adapter.Adapt(source));

        Assert.Contains("invalid Visualize ID", error.Message);
        Assert.Contains("501", error.Message);
    }

    private sealed class InvalidImageIdMapper : IRendererImageIdMapper
    {
        public VisualizerImageId Map(RenderImageId sourceId) => default;
    }

    private sealed class InvalidImageIdMapper : IRendererImageIdMapper
    {
        public VisualizerImageId Map(RenderImageId sourceId) => default;
    }

    private sealed class OffsetImageIdMapper(ulong offset) : IRendererImageIdMapper
    {
        public VisualizerImageId Map(RenderImageId sourceId) =>
            new(checked(sourceId.Value + offset));
    }

    private static RenderFrame CreateSingleCommandFrame() =>
        new(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            [
                new RenderDrawCommand(
                    new RenderResourceId(1),
                    new RenderResourceId(2),
                    Matrix4x4.Identity,
                    indexCount: 3,
                    firstIndex: 0,
                    baseVertex: 0,
                    RendererRepresentation.Near,
                    new RenderResourceId(3),
                    instanceCount: 2,
                    firstInstance: 1,
                    entity: new RenderEntityId(777))
            ]);

    private sealed class OffsetResourceIdMapper(ulong offset) : IRendererResourceIdMapper
    {
        public VisualizerResourceId Map(RenderResourceId sourceId) =>
            new(checked(sourceId.Value + offset));
    }

    private sealed class InvalidResourceIdMapper : IRendererResourceIdMapper
    {
        public VisualizerResourceId Map(RenderResourceId sourceId) => default;
    }
}
