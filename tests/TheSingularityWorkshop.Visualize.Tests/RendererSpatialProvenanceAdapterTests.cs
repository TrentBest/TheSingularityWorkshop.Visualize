using System.Numerics;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class RendererSpatialProvenanceAdapterTests
{
    [Fact]
    public void AdaptWithProvenance_PreservesSourceCoordinateFrameAndSpatialUnit()
    {
        var source = new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            Array.Empty<RenderDrawCommand>(),
            "academy-cast",
            7,
            Array.Empty<RenderImageComposition>(),
            "world-right-handed-y-up",
            "meters",
            "academy-revision:7");

        var actual = new RendererFrameAdapter().AdaptWithProvenance(source);

        Assert.True(actual.HasSourceProvenance);
        Assert.True(actual.HasSpatialProvenance);
        Assert.Equal("academy-cast", actual.SourceId);
        Assert.Equal(7, actual.SourceRevision);
        Assert.Equal("academy-revision:7", actual.SourceRevisionId);
        Assert.Equal("world-right-handed-y-up", actual.CoordinateFrame);
        Assert.Equal("meters", actual.SpatialUnit);
    }

    [Fact]
    public void AdaptWithProvenance_PreservesSpatialProvenanceAlongsideObserverProvenance()
    {
        var source = new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            Array.Empty<RenderDrawCommand>(),
            "academy-cast",
            8,
            Array.Empty<RenderImageComposition>(),
            "academy-observer",
            4,
            "world-right-handed-y-up",
            "meters",
            "academy-revision:8");

        var actual = new RendererFrameAdapter().AdaptWithProvenance(source);

        Assert.True(actual.HasSourceProvenance);
        Assert.True(actual.HasSpatialProvenance);
        Assert.True(actual.HasObserverProvenance);
        Assert.Equal("academy-observer", actual.ObserverId);
        Assert.Equal(4, actual.ObserverRevision);
        Assert.Equal("world-right-handed-y-up", actual.CoordinateFrame);
        Assert.Equal("meters", actual.SpatialUnit);
    }

    [Fact]
    public void AdaptWithProvenance_LeavesLegacyFrameWithoutSpatialProvenance()
    {
        var source = new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            Array.Empty<RenderDrawCommand>(),
            "legacy-scene",
            1,
            "legacy-revision");

        var actual = new RendererFrameAdapter().AdaptWithProvenance(source);

        Assert.True(actual.HasSourceProvenance);
        Assert.False(actual.HasSpatialProvenance);
        Assert.False(actual.HasObserverProvenance);
        Assert.Null(actual.ObserverId);
        Assert.Equal(0, actual.ObserverRevision);
        Assert.Null(actual.CoordinateFrame);
        Assert.Null(actual.SpatialUnit);
    }
}
