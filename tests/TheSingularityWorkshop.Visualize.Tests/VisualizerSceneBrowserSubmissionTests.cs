using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerSceneBrowserSubmissionTests
{
    [Fact]
    public void ExperienceOwnedSceneSnapshotCanBeExportedThroughTheExistingBrowserV1Boundary()
    {
        // This is the provider-side integration seam: an Experience adapter maps its
        // stable scene/entity identities and resolved resources into VisualizerSceneSnapshot.
        // Visualize then creates the observer frame and exports the established browser envelope.
        var resources = new VisualizerResourceCatalog();
        resources.SetGeometry(new VisualizerResourceId(101), new VisualizerGeometry(3,
        [
            new VisualizerVertex(new Vector3(-2, 0, -2), Vector3.UnitY, Vector2.Zero, Vector4.One),
            new VisualizerVertex(new Vector3( 2, 0, -2), Vector3.UnitY, Vector2.UnitX, Vector4.One),
            new VisualizerVertex(new Vector3( 0, 0,  2), Vector3.UnitY, Vector2.UnitY, Vector4.One)
        ], [0, 1, 2]));
        resources.SetMaterial(new VisualizerResourceId(202),
            new VisualizerMaterial(4, new Vector4(0.18f, 0.24f, 0.30f, 1f)));

        var room = new VisualizerEntityId(40_001);
        var roomCommand = new VisualizerDrawCommand(
            new VisualizerResourceId(101),
            new VisualizerResourceId(202),
            Matrix4x4.CreateTranslation(20f, 0f, 14f),
            indexCount: 3,
            firstIndex: 0,
            baseVertex: 0,
            VisualizerRepresentation.Near,
            entity: room,
            partId: new VisualizerEntityPartId(40_002));
        var scene = new VisualizerSceneSnapshot(
            "history-museum-grand-hall",
            revision: 7,
            [
                new VisualizerSceneObject(room, layer: 0, isVisible: true, [roomCommand])
            ]);

        var view = new VisualizerView(
            new Vector3(20f, 1.7f, 4f),
            Matrix4x4.Identity,
            Matrix4x4.Identity);
        var frame = scene.CreateFrame(view);
        var json = VisualizerFrameSubmissionExporter.Export(
            frame,
            resources,
            new VisualizerFrameProvenance(
                "history-museum-grand-hall",
                7,
                "history-museum-grand-hall:7",
                "museum-visitor",
                12,
                "history-museum.local-right-handed",
                "meters"));

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal("visualize.browser-submission.v1", root.GetProperty("schema").GetString());
        Assert.Equal("history-museum-grand-hall", root.GetProperty("source").GetProperty("sourceId").GetString());
        Assert.Equal(7, root.GetProperty("source").GetProperty("sourceRevision").GetInt64());
        Assert.Equal("history-museum-grand-hall:7", root.GetProperty("source").GetProperty("sourceRevisionId").GetString());
        Assert.Equal("history-museum.local-right-handed", root.GetProperty("source").GetProperty("coordinateFrame").GetString());
        Assert.Equal("meters", root.GetProperty("source").GetProperty("spatialUnit").GetString());
        Assert.Equal("museum-visitor", root.GetProperty("observer").GetProperty("observerId").GetString());
        Assert.Equal(12, root.GetProperty("observer").GetProperty("observerRevision").GetInt64());

        var command = Assert.Single(root.GetProperty("commands").EnumerateArray());
        Assert.Equal(40_001UL, command.GetProperty("entityId").GetUInt64());
        Assert.Equal(40_002UL, command.GetProperty("partId").GetUInt64());
        Assert.Equal("near", command.GetProperty("representation").GetString());
        Assert.Equal(101UL, command.GetProperty("geometryId").GetUInt64());
        Assert.Equal(202UL, command.GetProperty("materialId").GetUInt64());
        Assert.Equal(1, root.GetProperty("geometries").GetArrayLength());
        Assert.Equal(1, root.GetProperty("materials").GetArrayLength());
    }

    [Fact]
    public void SceneBrowserExportFailsClosedWhenAReferencedResourceIsNotResolved()
    {
        var room = new VisualizerEntityId(40_001);
        var command = new VisualizerDrawCommand(
            new VisualizerResourceId(999),
            new VisualizerResourceId(202),
            Matrix4x4.Identity,
            3, 0, 0,
            VisualizerRepresentation.Near,
            entity: room);
        var scene = new VisualizerSceneSnapshot(
            "history-museum-grand-hall",
            1,
            [new VisualizerSceneObject(room, 0, true, [command])]);

        Assert.Throws<InvalidOperationException>(() =>
            VisualizerFrameSubmissionExporter.Export(
                scene.CreateFrame(new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity)),
                new VisualizerResourceCatalog(),
                new VisualizerFrameProvenance(
                    "history-museum-grand-hall", 1,
                    coordinateFrame: "history-museum.local-right-handed",
                    spatialUnit: "meters")));
    }
}
