using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;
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
                    partId: new RenderEntityPartId(888),
                    semanticRole: "warren.occupant"),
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
        Assert.Equal("warren.occupant", first.SemanticRole);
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
    public void AdaptWithProvenance_PreservesObserverIdentityAndRevisionBesideSourceProvenance()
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
                    RendererRepresentation.Near)
            ],
            "retail-scene",
            17,
            "aisle-observer",
            29,
            "retail-scene-revision:17");

        var actual = new RendererFrameAdapter().AdaptWithProvenance(source);

        Assert.True(actual.HasSourceProvenance);
        Assert.Equal("retail-scene", actual.SourceId);
        Assert.Equal(17, actual.SourceRevision);
        Assert.Equal("retail-scene-revision:17", actual.SourceRevisionId);
        Assert.True(actual.HasObserverProvenance);
        Assert.Equal("aisle-observer", actual.ObserverId);
        Assert.Equal(29, actual.ObserverRevision);
    }

    [Fact]
    public void AdaptWithProvenance_LeavesObserverProvenanceAbsentForLegacySourceFrames()
    {
        var actual = new RendererFrameAdapter().AdaptWithProvenance(
            new RenderFrame(
                new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
                [],
                "legacy-source",
                3));

        Assert.True(actual.HasSourceProvenance);
        Assert.Equal("legacy-source", actual.SourceId);
        Assert.Equal(3, actual.SourceRevision);
        Assert.False(actual.HasObserverProvenance);
        Assert.Null(actual.ObserverId);
        Assert.Equal(0, actual.ObserverRevision);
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

    [Fact]
    public void AdaptedRendererFrame_PlansAndEncodesBackendWorkloadWithoutLosingSelectionOrIdentity()
    {
        VisualizerVertex[] vertices =
        [
            new VisualizerVertex(Vector3.Zero, Vector3.UnitZ, Vector2.Zero, Vector4.One),
            new VisualizerVertex(Vector3.UnitX, Vector3.UnitZ, Vector2.UnitX, Vector4.One),
            new VisualizerVertex(Vector3.UnitY, Vector3.UnitZ, Vector2.UnitY, Vector4.One)
        ];
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(101), new VisualizerGeometry(4, vertices, [0, 1, 2]));
        catalog.SetGeometry(new VisualizerResourceId(104), new VisualizerGeometry(7, vertices, [0, 1, 2]));
        catalog.SetMaterial(new VisualizerResourceId(202), new VisualizerMaterial(5, new Vector4(0.2f, 0.4f, 0.6f, 1)));
        catalog.SetMaterial(new VisualizerResourceId(205), new VisualizerMaterial(8, Vector4.One));
        catalog.SetInstances(new VisualizerResourceId(303), new VisualizerInstanceBuffer(9,
        [
            new VisualizerInstance(Matrix4x4.Identity, Vector4.One),
            new VisualizerInstance(Matrix4x4.CreateTranslation(1, 0, 0), new Vector4(1, 0, 0, 1)),
            new VisualizerInstance(Matrix4x4.CreateTranslation(2, 0, 0), new Vector4(0, 1, 0, 1))
        ]));

        var source = new RenderFrame(
            new RenderView(new Vector3(10, 11, 12), Matrix4x4.Identity, Matrix4x4.Identity),
            [
                new RenderDrawCommand(
                    new RenderResourceId(101),
                    new RenderResourceId(202),
                    Matrix4x4.Identity,
                    indexCount: 3,
                    firstIndex: 0,
                    baseVertex: 0,
                    RendererRepresentation.Interactive,
                    new RenderResourceId(303),
                    instanceCount: 2,
                    firstInstance: 1,
                    entity: new RenderEntityId(777),
                    partId: new RenderEntityPartId(888)),
                new RenderDrawCommand(
                    new RenderResourceId(104),
                    new RenderResourceId(205),
                    Matrix4x4.CreateTranslation(5, 0, 0),
                    indexCount: 3,
                    firstIndex: 0,
                    baseVertex: 0,
                    RendererRepresentation.Distant,
                    entity: new RenderEntityId(999),
                    partId: new RenderEntityPartId(1000))
            ],
            "renderer-to-visualize-proof",
            42,
            "renderer-revision:42");

        var adapted = new RendererFrameAdapter().AdaptWithProvenance(source);
        var plan = VisualizerFrameResourcePlanner.Plan(adapted.Frame, catalog);
        var workload = VisualizerFrameWorkloadEncoder.Encode(plan);

        Assert.Equal("renderer-to-visualize-proof", adapted.SourceId);
        Assert.Equal(42, adapted.SourceRevision);
        Assert.Equal("renderer-revision:42", adapted.SourceRevisionId);
        Assert.Equal(2, workload.Draws.Count);
        Assert.Equal(6, workload.VertexCount);
        Assert.Equal(6, workload.IndexCount);
        // Three source-owned instance records plus one synthesized record for the non-instanced draw.
        Assert.Equal(4, workload.InstanceCount);

        var interactive = workload.Draws[0];
        Assert.Equal(777UL, interactive.Entity.Value);
        Assert.Equal(888UL, interactive.PartId.Value);
        Assert.Equal(101UL, interactive.Geometry.Value);
        Assert.Equal(4UL, interactive.GeometryRevision);
        Assert.Equal(202UL, interactive.Material.Value);
        Assert.Equal(5UL, interactive.MaterialRevision);
        Assert.Equal(303UL, interactive.Instances.Value);
        Assert.Equal(9UL, interactive.InstanceRevision);
        Assert.Equal(1, interactive.FirstInstance);
        Assert.Equal(2, interactive.InstanceCount);
        Assert.Equal(VisualizerRepresentation.Interactive, interactive.Representation);

        var distant = workload.Draws[1];
        Assert.Equal(999UL, distant.Entity.Value);
        Assert.Equal(1000UL, distant.PartId.Value);
        Assert.Equal(104UL, distant.Geometry.Value);
        Assert.Equal(7UL, distant.GeometryRevision);
        Assert.Equal(205UL, distant.Material.Value);
        Assert.Equal(8UL, distant.MaterialRevision);
        Assert.False(distant.Instances.IsValid);
        Assert.Null(distant.InstanceRevision);
        // The complete three-record source buffer is packed before the synthesized non-instanced draw record.
        Assert.Equal(3, distant.FirstInstance);
        Assert.Equal(1, distant.InstanceCount);
        Assert.Equal(VisualizerRepresentation.Distant, distant.Representation);
    }

    [Fact]
    public void ExportWithProvenance_PreservesRendererSourceObserverAndResourceIdentity()
    {
        var geometryId = new VisualizerResourceId(101);
        var materialId = new VisualizerResourceId(202);
        var resources = new VisualizerResourceCatalog();
        resources.SetGeometry(geometryId, new VisualizerGeometry(
            revision: 3,
            vertices:
            [
                new VisualizerVertex(Vector3.Zero, Vector3.UnitZ, Vector2.Zero, Vector4.One),
                new VisualizerVertex(Vector3.UnitX, Vector3.UnitZ, Vector2.UnitX, Vector4.One),
                new VisualizerVertex(Vector3.UnitY, Vector3.UnitZ, Vector2.UnitY, Vector4.One)
            ],
            indices: [0, 1, 2]));
        resources.SetMaterial(materialId, new VisualizerMaterial(
            revision: 5,
            baseColor: new Vector4(0.2f, 0.4f, 0.6f, 1f)));

        var source = new RenderFrame(
            new RenderView(new Vector3(4, 5, 6), Matrix4x4.Identity, Matrix4x4.Identity),
            [
                new RenderDrawCommand(
                    new RenderResourceId(101),
                    new RenderResourceId(202),
                    Matrix4x4.CreateTranslation(7, 8, 9),
                    indexCount: 3,
                    firstIndex: 0,
                    baseVertex: 0,
                    RendererRepresentation.Interactive,
                    entity: new RenderEntityId(7001),
                    partId: new RenderEntityPartId(4))
            ],
            "shipbuilder.space-trial/vessel-17/run-319",
            19,
            Array.Empty<RenderImageComposition>(),
            "shipbuilder.observer/chase",
            23,
            "ShipBuilder.world",
            "meters",
            "design=17@8|physics=d97b09d");

        var adapted = new RendererFrameAdapter().AdaptWithProvenance(source);
        var json = RendererFrameSubmissionExporter.Export(adapted, resources);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal(VisualizerFrameSubmissionExporter.Schema, root.GetProperty("schema").GetString());
        var sourceJson = root.GetProperty("source");
        Assert.Equal("shipbuilder.space-trial/vessel-17/run-319", sourceJson.GetProperty("sourceId").GetString());
        Assert.Equal(19, sourceJson.GetProperty("sourceRevision").GetInt64());
        Assert.Equal("design=17@8|physics=d97b09d", sourceJson.GetProperty("sourceRevisionId").GetString());
        Assert.Equal("ShipBuilder.world", sourceJson.GetProperty("coordinateFrame").GetString());
        Assert.Equal("meters", sourceJson.GetProperty("spatialUnit").GetString());

        var observerJson = root.GetProperty("observer");
        Assert.Equal("shipbuilder.observer/chase", observerJson.GetProperty("observerId").GetString());
        Assert.Equal(23, observerJson.GetProperty("observerRevision").GetInt64());

        var command = root.GetProperty("commands")[0];
        Assert.Equal(101UL, command.GetProperty("geometryId").GetUInt64());
        Assert.Equal(202UL, command.GetProperty("materialId").GetUInt64());
        Assert.Equal(7001UL, command.GetProperty("entityId").GetUInt64());
        Assert.Equal(4UL, command.GetProperty("partId").GetUInt64());
        Assert.Equal(3UL, root.GetProperty("geometries")[0].GetProperty("revision").GetUInt64());
        Assert.Equal(5UL, root.GetProperty("materials")[0].GetProperty("revision").GetUInt64());
    }


    [Fact]
    public void AdaptSnapshot_PreservesImmutableSceneSourceAndHostObserverRevisions()
    {
        var entity = new RenderSceneEntity(
            new RenderEntityId(7001),
            "ship.hull",
            Matrix4x4.CreateTranslation(3, 4, 5),
            new RenderResourceId(101),
            new RenderResourceId(202),
            indexCount: 3,
            firstIndex: 0,
            baseVertex: 0,
            RendererRepresentation.Interactive,
            partId: new RenderEntityPartId(4));
        var snapshot = new RenderSceneSnapshot(
            "shipbuilder.space-trial/vessel-17/run-319",
            19,
            "ShipBuilder.world",
            "meters",
            [entity],
            [
                new RenderSceneResource(new RenderResourceId(101), RenderSceneResourceKind.Geometry, 18),
                new RenderSceneResource(new RenderResourceId(202), RenderSceneResourceKind.Material, 19)
            ],
            "design=17@8|physics=d97b09d");
        var view = new RenderView(
            new Vector3(4, 5, 6),
            Matrix4x4.CreateTranslation(-4, -5, -6),
            Matrix4x4.CreatePerspectiveFieldOfView(0.9f, 16f / 9f, 0.1f, 10_000f));

        var actual = new RendererFrameAdapter().AdaptSnapshot(
            snapshot, view, "shipbuilder.observer/chase", 23);

        Assert.True(actual.HasSourceProvenance);
        Assert.Equal(snapshot.SourceId, actual.SourceId);
        Assert.Equal(snapshot.SourceRevision, actual.SourceRevision);
        Assert.Equal(snapshot.SourceRevisionId, actual.SourceRevisionId);
        Assert.Equal(snapshot.CoordinateFrame, actual.CoordinateFrame);
        Assert.Equal(snapshot.SpatialUnit, actual.SpatialUnit);
        Assert.True(actual.HasObserverProvenance);
        Assert.Equal("shipbuilder.observer/chase", actual.ObserverId);
        Assert.Equal(23, actual.ObserverRevision);
        var command = Assert.Single(actual.Frame.Commands);
        Assert.Equal(101UL, command.Geometry.Value);
        Assert.Equal(202UL, command.Material.Value);
        Assert.Equal(7001UL, command.Entity.Value);
        Assert.Equal(4UL, command.PartId.Value);
        Assert.Equal(VisualizerRepresentation.Interactive, command.Representation);

        var resources = new VisualizerResourceCatalog();
        resources.SetGeometry(new VisualizerResourceId(101), new VisualizerGeometry(
            revision: 18,
            vertices:
            [
                new VisualizerVertex(Vector3.Zero, Vector3.UnitZ, Vector2.Zero, Vector4.One),
                new VisualizerVertex(Vector3.UnitX, Vector3.UnitZ, Vector2.UnitX, Vector4.One),
                new VisualizerVertex(Vector3.UnitY, Vector3.UnitZ, Vector2.UnitY, Vector4.One)
            ],
            indices: [0, 1, 2]));
        resources.SetMaterial(new VisualizerResourceId(202), new VisualizerMaterial(
            revision: 19,
            baseColor: new Vector4(0.2f, 0.4f, 0.6f, 1f)));

        var json = RendererFrameSubmissionExporter.ExportSnapshot(
            snapshot, view, "shipbuilder.observer/chase", 23, resources);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(VisualizerFrameSubmissionExporter.Schema, root.GetProperty("schema").GetString());
        Assert.Equal(snapshot.SourceId, root.GetProperty("source").GetProperty("sourceId").GetString());
        Assert.Equal(snapshot.SourceRevision, root.GetProperty("source").GetProperty("sourceRevision").GetInt64());
        Assert.Equal("shipbuilder.observer/chase", root.GetProperty("observer").GetProperty("observerId").GetString());
        Assert.Equal(23, root.GetProperty("observer").GetProperty("observerRevision").GetInt64());
        Assert.Equal(18UL, root.GetProperty("geometries")[0].GetProperty("revision").GetUInt64());
        Assert.Equal(19UL, root.GetProperty("materials")[0].GetProperty("revision").GetUInt64());
        Assert.Equal(7001UL, root.GetProperty("commands")[0].GetProperty("entityId").GetUInt64());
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
