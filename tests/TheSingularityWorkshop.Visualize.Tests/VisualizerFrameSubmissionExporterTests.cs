using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerFrameSubmissionExporterTests
{
    [Fact]
    public void Export_PreservesFrameOrderLogicalResourcesAndSourceProvenance()
    {
        var catalog = CreateCatalog();
        var view = new VisualizerView(
            new Vector3(1, 2, 3),
            Matrix4x4.CreateTranslation(4, 5, 6),
            Matrix4x4.CreateScale(2, 3, 4));
        var command = new VisualizerDrawCommand(
            new VisualizerResourceId(10),
            new VisualizerResourceId(20),
            Matrix4x4.CreateTranslation(7, 8, 9),
            indexCount: 3,
            firstIndex: 0,
            baseVertex: 0,
            VisualizerRepresentation.Interactive,
            new VisualizerResourceId(30),
            instanceCount: 1,
            firstInstance: 1,
            new VisualizerEntityId(777),
            new VisualizerEntityPartId(888),
            semanticRole: "warren.occupant");
        var distantCommand = new VisualizerDrawCommand(
            new VisualizerResourceId(10),
            new VisualizerResourceId(20),
            Matrix4x4.Identity,
            indexCount: 3,
            firstIndex: 0,
            baseVertex: 0,
            VisualizerRepresentation.Distant,
            new VisualizerResourceId(30),
            instanceCount: 1,
            firstInstance: 0,
            semanticRole: "terrain.stratum");
        var frame = new VisualizerFrame(view, [command, distantCommand]);

        var json = VisualizerFrameSubmissionExporter.Export(
            frame,
            catalog,
            new VisualizerFrameProvenance("profiles-deterministic-fixture", 42, "revision:42:fixture",
                "profiles-observer", 9, "world-right-handed", "meters"));

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal("visualize.browser-submission.v1", root.GetProperty("schema").GetString());
        Assert.Equal("profiles-deterministic-fixture", root.GetProperty("source").GetProperty("sourceId").GetString());
        Assert.Equal(42, root.GetProperty("source").GetProperty("sourceRevision").GetInt64());
        Assert.Equal("revision:42:fixture", root.GetProperty("source").GetProperty("sourceRevisionId").GetString());
        Assert.Equal("profiles-observer", root.GetProperty("observer").GetProperty("observerId").GetString());
        Assert.Equal(9, root.GetProperty("observer").GetProperty("observerRevision").GetInt64());
        Assert.Equal("world-right-handed", root.GetProperty("source").GetProperty("coordinateFrame").GetString());
        Assert.Equal("meters", root.GetProperty("source").GetProperty("spatialUnit").GetString());

        var observer = root.GetProperty("view").GetProperty("observerPosition").EnumerateArray().Select(x => x.GetSingle()).ToArray();
        Assert.Equal(new[] { 1f, 2f, 3f }, observer);
        var viewMatrix = root.GetProperty("view").GetProperty("viewMatrix").EnumerateArray().Select(x => x.GetSingle()).ToArray();
        Assert.Equal(16, viewMatrix.Length);
        Assert.Equal(4f, viewMatrix[12]);
        Assert.Equal(5f, viewMatrix[13]);
        Assert.Equal(6f, viewMatrix[14]);

        var commands = root.GetProperty("commands");
        Assert.Equal(2, commands.GetArrayLength());
        Assert.Equal("interactive", commands[0].GetProperty("representation").GetString());
        Assert.Equal("distant", commands[1].GetProperty("representation").GetString());
        Assert.Equal(10UL, commands[0].GetProperty("geometryId").GetUInt64());
        Assert.Equal(20UL, commands[0].GetProperty("materialId").GetUInt64());
        Assert.Equal(30UL, commands[0].GetProperty("instanceResourceId").GetUInt64());
        Assert.Equal(3, commands[0].GetProperty("indexCount").GetInt32());
        Assert.Equal(777UL, commands[0].GetProperty("entityId").GetUInt64());
        Assert.Equal(888UL, commands[0].GetProperty("partId").GetUInt64());
        Assert.Equal("warren.occupant", commands[0].GetProperty("semanticRole").GetString());

        var geometries = root.GetProperty("geometries");
        Assert.Equal(1, geometries.GetArrayLength());
        Assert.Equal("position.xyz.float32", geometries[0].GetProperty("vertexLayout").GetString());
        Assert.Equal(9, geometries[0].GetProperty("positions").GetArrayLength());
        Assert.Equal(3, geometries[0].GetProperty("indices").GetArrayLength());
        Assert.Equal(5UL, geometries[0].GetProperty("revision").GetUInt64());

        Assert.Equal(1, root.GetProperty("materials").GetArrayLength());
        Assert.Equal(1, root.GetProperty("instances").GetArrayLength());
        Assert.Equal(7UL, root.GetProperty("instances")[0].GetProperty("revision").GetUInt64());
        Assert.Equal(2, root.GetProperty("instances")[0].GetProperty("values").GetArrayLength());
        var identityMap = root.GetProperty("instances")[0].GetProperty("identityMap");
        Assert.Equal(2, identityMap.GetArrayLength());
        Assert.Equal(0UL, identityMap[0].GetProperty("entityId").GetUInt64());
        Assert.Equal("distant", identityMap[0].GetProperty("representation").GetString());
        Assert.Equal("terrain.stratum", identityMap[0].GetProperty("semanticRole").GetString());
        Assert.Equal(777UL, identityMap[1].GetProperty("entityId").GetUInt64());
        Assert.Equal(888UL, identityMap[1].GetProperty("partId").GetUInt64());
        Assert.Equal("interactive", identityMap[1].GetProperty("representation").GetString());
        Assert.Equal("warren.occupant", identityMap[1].GetProperty("semanticRole").GetString());
    }

    [Fact]
    public void Export_PreservesFullWidthSemanticIdsAsExactDecimalStrings()
    {
        var catalog = CreateCatalog();
        var command = new VisualizerDrawCommand(
            new VisualizerResourceId(10),
            new VisualizerResourceId(20),
            Matrix4x4.Identity,
            3, 0, 0,
            VisualizerRepresentation.Interactive,
            entity: new VisualizerEntityId(ulong.MaxValue),
            partId: new VisualizerEntityPartId(ulong.MaxValue - 1));
        var json = VisualizerFrameSubmissionExporter.Export(
            new VisualizerFrame(View(), [command]),
            catalog,
            new VisualizerFrameProvenance("academy", 1));

        using var document = JsonDocument.Parse(json);
        var draw = document.RootElement.GetProperty("commands")[0];
        Assert.Equal(ulong.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
            draw.GetProperty("entityId").GetString());
        Assert.Equal((ulong.MaxValue - 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
            draw.GetProperty("partId").GetString());
    }

    [Fact]
    public void Export_RejectsMissingResourcesAndInvalidDrawRangesBeforeSerialization()
    {
        var catalog = CreateCatalog();
        var missingGeometry = new VisualizerDrawCommand(
            new VisualizerResourceId(999),
            new VisualizerResourceId(20),
            Matrix4x4.Identity,
            3,
            0,
            0,
            VisualizerRepresentation.Near);

        var error = Assert.Throws<InvalidOperationException>(() =>
            VisualizerFrameSubmissionExporter.Export(
                new VisualizerFrame(View(), [missingGeometry]),
                catalog,
                new VisualizerFrameProvenance(null, 0)));

        Assert.Contains("Draw command 0", error.Message);
        Assert.Contains("geometry", error.Message);
    }

    [Fact]
    public void Export_OmitsIdentityMapWhenAGroupedDrawCannotIdentifyEachInstance()
    {
        var catalog = CreateCatalog();
        var grouped = new VisualizerDrawCommand(
            new VisualizerResourceId(10),
            new VisualizerResourceId(20),
            Matrix4x4.Identity,
            3, 0, 0,
            VisualizerRepresentation.Interactive,
            new VisualizerResourceId(30),
            instanceCount: 2,
            firstInstance: 0,
            entity: new VisualizerEntityId(777),
            partId: new VisualizerEntityPartId(888));
        var json = VisualizerFrameSubmissionExporter.Export(
            new VisualizerFrame(View(), [grouped]),
            catalog,
            new VisualizerFrameProvenance("source", 1));

        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.GetProperty("instances")[0].TryGetProperty("identityMap", out _));
    }

    [Fact]
    public void Export_PreservesFullWidthSemanticIdsInInstanceIdentityMap()
    {
        var catalog = CreateCatalog();
        var first = new VisualizerDrawCommand(
            new VisualizerResourceId(10), new VisualizerResourceId(20), Matrix4x4.Identity,
            3, 0, 0, VisualizerRepresentation.Interactive, new VisualizerResourceId(30),
            instanceCount: 1, firstInstance: 0,
            entity: new VisualizerEntityId(ulong.MaxValue),
            partId: new VisualizerEntityPartId(ulong.MaxValue - 1));
        var second = new VisualizerDrawCommand(
            new VisualizerResourceId(10), new VisualizerResourceId(20), Matrix4x4.Identity,
            3, 0, 0, VisualizerRepresentation.Near, new VisualizerResourceId(30),
            instanceCount: 1, firstInstance: 1,
            entity: new VisualizerEntityId(42),
            partId: new VisualizerEntityPartId(43));
        var json = VisualizerFrameSubmissionExporter.Export(
            new VisualizerFrame(View(), [first, second]),
            catalog,
            new VisualizerFrameProvenance("source", 1));

        using var document = JsonDocument.Parse(json);
        var identity = document.RootElement.GetProperty("instances")[0].GetProperty("identityMap")[0];
        Assert.Equal(ulong.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
            identity.GetProperty("entityId").GetString());
        Assert.Equal((ulong.MaxValue - 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
            identity.GetProperty("partId").GetString());
    }

    [Fact]
    public void Export_OmitsIdentityMapWhenInstanceRangesOverlap()
    {
        var catalog = CreateCatalog();
        var first = new VisualizerDrawCommand(
            new VisualizerResourceId(10), new VisualizerResourceId(20), Matrix4x4.Identity,
            3, 0, 0, VisualizerRepresentation.Interactive, new VisualizerResourceId(30),
            instanceCount: 1, firstInstance: 0,
            entity: new VisualizerEntityId(1), partId: new VisualizerEntityPartId(1));
        var duplicate = new VisualizerDrawCommand(
            new VisualizerResourceId(10), new VisualizerResourceId(20), Matrix4x4.Identity,
            3, 0, 0, VisualizerRepresentation.Near, new VisualizerResourceId(30),
            instanceCount: 1, firstInstance: 0,
            entity: new VisualizerEntityId(2), partId: new VisualizerEntityPartId(2));
        var json = VisualizerFrameSubmissionExporter.Export(
            new VisualizerFrame(View(), [first, duplicate]),
            catalog,
            new VisualizerFrameProvenance("source", 1));

        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.GetProperty("instances")[0].TryGetProperty("identityMap", out _));
    }

    [Fact]
    public void Export_OmitsIdentityMapWhenInstanceRangesDoNotCoverTheWholeBuffer()
    {
        var catalog = CreateCatalog();
        var onlySecond = new VisualizerDrawCommand(
            new VisualizerResourceId(10),
            new VisualizerResourceId(20),
            Matrix4x4.Identity,
            3, 0, 0,
            VisualizerRepresentation.Near,
            new VisualizerResourceId(30),
            instanceCount: 1,
            firstInstance: 1,
            entity: new VisualizerEntityId(777),
            partId: new VisualizerEntityPartId(888));
        var json = VisualizerFrameSubmissionExporter.Export(
            new VisualizerFrame(View(), [onlySecond]),
            catalog,
            new VisualizerFrameProvenance("source", 1));

        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.GetProperty("instances")[0].TryGetProperty("identityMap", out _));
    }

    [Fact]
    public void Provenance_RejectsIncompleteSpatialProvenance()
    {
        Assert.Throws<ArgumentException>(() =>
            new VisualizerFrameProvenance("source", 1, coordinateFrame: "world"));
        Assert.Throws<ArgumentException>(() =>
            new VisualizerFrameProvenance("source", 1, spatialUnit: "meters"));
        Assert.Throws<ArgumentException>(() =>
            new VisualizerFrameProvenance(null, 0, coordinateFrame: "world", spatialUnit: "meters"));
    }

    [Fact]
    public void Provenance_RejectsObserverRevisionWithoutIdentity()
    {
        Assert.Throws<ArgumentException>(() =>
            new VisualizerFrameProvenance("source", 1, observerRevision: 1));
        Assert.Throws<ArgumentException>(() =>
            new VisualizerFrameProvenance(null, 0, observerId: "observer"));
    }

    [Fact]
    public void Provenance_RejectsRevisionWithoutSourceIdentity()
    {
        Assert.Throws<ArgumentException>(() => new VisualizerFrameProvenance(null, 1));
        Assert.Throws<ArgumentException>(() => new VisualizerFrameProvenance(null, 0, "revision-token"));
    }

    private static VisualizerResourceCatalog CreateCatalog()
    {
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(10), new VisualizerGeometry(5,
        [
            new VisualizerVertex(new Vector3(1, 2, 3), Vector3.UnitZ, Vector2.Zero, Vector4.One),
            new VisualizerVertex(new Vector3(4, 5, 6), Vector3.UnitZ, Vector2.UnitX, Vector4.One),
            new VisualizerVertex(new Vector3(7, 8, 9), Vector3.UnitZ, Vector2.UnitY, Vector4.One)
        ], [0, 1, 2]));
        catalog.SetMaterial(new VisualizerResourceId(20), new VisualizerMaterial(6, new Vector4(0.1f, 0.2f, 0.3f, 1f)));
        catalog.SetInstances(new VisualizerResourceId(30), new VisualizerInstanceBuffer(7,
        [
            new VisualizerInstance(Matrix4x4.Identity, Vector4.One),
            new VisualizerInstance(Matrix4x4.CreateTranslation(11, 12, 13), new Vector4(0.4f, 0.5f, 0.6f, 1f))
        ]));
        return catalog;
    }

    private static VisualizerView View() =>
        new(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity);
}
