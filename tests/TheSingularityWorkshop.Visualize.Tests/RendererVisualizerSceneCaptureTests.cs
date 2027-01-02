using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class RendererVisualizerSceneCaptureTests
{
    [Fact]
    public void ExportPresentation_UsesOneRevisionBoundSceneAndResourceCapture()
    {
        var snapshot = CreateSnapshot("capsule-clinic/session", 42);
        var resources = CreateResources();
        var capture = new RendererVisualizerSceneCapture(
            snapshot,
            new RevisionBoundResources(snapshot.SourceId, snapshot.SourceRevision, resources));

        var json = RendererFrameSubmissionExporter.ExportPresentation(
            capture,
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            "capsule-clinic/observer/front",
            7);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(VisualizerFrameSubmissionExporter.Schema, root.GetProperty("schema").GetString());
        Assert.Equal(snapshot.SourceId, root.GetProperty("source").GetProperty("sourceId").GetString());
        Assert.Equal(42, root.GetProperty("source").GetProperty("sourceRevision").GetInt64());
        Assert.Equal("capsule-clinic/observer/front", root.GetProperty("observer").GetProperty("observerId").GetString());
        Assert.Equal(7, root.GetProperty("observer").GetProperty("observerRevision").GetInt64());
        Assert.Equal(3UL, root.GetProperty("geometries")[0].GetProperty("revision").GetUInt64());
        Assert.Equal(5UL, root.GetProperty("materials")[0].GetProperty("revision").GetUInt64());
        Assert.Equal(7001UL, root.GetProperty("commands")[0].GetProperty("entityId").GetUInt64());
    }

    [Fact]
    public void ExportPresentation_RejectsCaptureWithoutVisualizerResources()
    {
        var capture = new RendererVisualizerSceneCapture(CreateSnapshot("source", 6));

        var error = Assert.Throws<InvalidOperationException>(() =>
            RendererFrameSubmissionExporter.ExportPresentation(
                capture,
                new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
                "observer",
                1));

        Assert.Contains("does not include Visualize resources", error.Message);
    }

    [Fact]
    public void ExportPresentation_RejectsUnboundResourceProvider()
    {
        var capture = new RendererVisualizerSceneCapture(
            CreateSnapshot("source", 6),
            CreateResources());

        var error = Assert.Throws<InvalidOperationException>(() =>
            RendererFrameSubmissionExporter.ExportPresentation(
                capture,
                new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
                "observer",
                1));

        Assert.Contains("revision-bound", error.Message);
    }

    [Fact]
    public void SceneCapture_RejectsResourceProviderFromAnotherSourceRevision()
    {
        var snapshot = CreateSnapshot("source", 6);
        var provider = new RevisionBoundResources("source", 5, CreateResources());

        var error = Assert.Throws<ArgumentException>(() =>
            new RendererVisualizerSceneCapture(snapshot, provider));

        Assert.Contains("does not belong", error.Message);
    }

    private static RenderSceneSnapshot CreateSnapshot(string sourceId, long revision)
    {
        var entity = new RenderSceneEntity(
            new RenderEntityId(7001),
            "clinic.board.cell",
            Matrix4x4.Identity,
            new RenderResourceId(101),
            new RenderResourceId(202),
            3,
            0,
            0,
            RendererRepresentation.Interactive,
            partId: new RenderEntityPartId(4));

        return new RenderSceneSnapshot(
            sourceId,
            revision,
            "capsule-clinic.world",
            "meters",
            [entity],
            [
                new RenderSceneResource(new RenderResourceId(101), RenderSceneResourceKind.Geometry, 3),
                new RenderSceneResource(new RenderResourceId(202), RenderSceneResourceKind.Material, 5)
            ],
            $"source-revision:{revision}");
    }

    private static VisualizerResourceCatalog CreateResources()
    {
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(101), new VisualizerGeometry(
            3,
            [
                new VisualizerVertex(Vector3.Zero, Vector3.UnitZ, Vector2.Zero, Vector4.One),
                new VisualizerVertex(Vector3.UnitX, Vector3.UnitZ, Vector2.UnitX, Vector4.One),
                new VisualizerVertex(Vector3.UnitY, Vector3.UnitZ, Vector2.UnitY, Vector4.One)
            ],
            [0, 1, 2]));
        catalog.SetMaterial(new VisualizerResourceId(202), new VisualizerMaterial(
            5,
            new Vector4(0.2f, 0.4f, 0.6f, 1f)));
        return catalog;
    }

    private sealed class RevisionBoundResources(
        string sourceId,
        long sourceRevision,
        IVisualizerResourceProvider inner) :
        IVisualizerResourceProvider,
        IRendererVisualizerSceneResourceRevision
    {
        public string SourceId { get; } = sourceId;
        public long SourceRevision { get; } = sourceRevision;

        public bool TryGetGeometry(VisualizerResourceId id, out VisualizerGeometry? geometry) =>
            inner.TryGetGeometry(id, out geometry);

        public bool TryGetMaterial(VisualizerResourceId id, out VisualizerMaterial? material) =>
            inner.TryGetMaterial(id, out material);

        public bool TryGetInstances(VisualizerResourceId id, out VisualizerInstanceBuffer? instances) =>
            inner.TryGetInstances(id, out instances);
    }
}
