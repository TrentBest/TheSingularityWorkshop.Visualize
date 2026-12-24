using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerFrameSequenceExporterTests
{
    [Fact]
    public void Export_ProducesStableFramesManifestAndSequenceDigest()
    {
        var first = Input(0, 0);
        var second = Input(1, TimeSpan.TicksPerSecond);
        var a = VisualizerFrameSequenceExporter.Export("railway-first-lap", [first, second]);
        var b = VisualizerFrameSequenceExporter.Export("railway-first-lap", [Input(0, 0), Input(1, TimeSpan.TicksPerSecond)]);

        Assert.Equal(a.SequenceSha256, b.SequenceSha256);
        Assert.Equal(a.ManifestJson, b.ManifestJson);
        Assert.Equal(2, a.Frames.Count);
        Assert.All(a.Frames, frame =>
        {
            Assert.Equal("image/svg+xml", frame.MediaType);
            Assert.StartsWith("<svg", System.Text.Encoding.UTF8.GetString(frame.Content.Span));
            Assert.Equal(64, frame.Sha256.Length);
        });

        using var manifest = JsonDocument.Parse(a.ManifestJson);
        Assert.Equal("visualize.frame-sequence.v1", manifest.RootElement.GetProperty("schema").GetString());
        Assert.Equal("frame-sequence/animatic-not-video", manifest.RootElement.GetProperty("representation").GetString());
        Assert.Equal(a.SequenceSha256, manifest.RootElement.GetProperty("sequenceSha256").GetString());
        Assert.Equal(2, manifest.RootElement.GetProperty("frames").GetArrayLength());

        using var unsignedManifest = JsonDocument.Parse(a.UnsignedManifestBytes);
        Assert.False(unsignedManifest.RootElement.TryGetProperty("sequenceSha256", out _));
        Assert.Equal(a.SequenceSha256, ComputeSequenceDigest(a.UnsignedManifestBytes, a.Frames));
        byte[] exposedBytes = a.UnsignedManifestBytes;
        exposedBytes[0] ^= 0xff;
        Assert.NotEqual(exposedBytes, a.UnsignedManifestBytes);
    }

    [Fact]
    public void Export_RejectsNonContiguousOrOutOfOrderFrameIndices()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            VisualizerFrameSequenceExporter.Export("sequence", [Input(1, 0)]));
        Assert.Contains("contiguous and ordered", error.Message);
    }

    [Fact]
    public void Export_RejectsSourceRevisionDrift()
    {
        var first = Input(0, 0);
        var second = Input(1, TimeSpan.TicksPerSecond, sourceRevision: "revision-b");
        var error = Assert.Throws<ArgumentException>(() =>
            VisualizerFrameSequenceExporter.Export("sequence", [first, second]));
        Assert.Contains("provenance drift", error.Message);
    }

    [Fact]
    public void Export_RejectsOverlappingPresentationIntervals()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            VisualizerFrameSequenceExporter.Export("sequence", [Input(0, 0), Input(1, 1)]));
        Assert.Contains("overlaps or precedes", error.Message);
    }

    [Fact]
    public void Export_FailsInsteadOfFinalizingWhenResourcesAreMissing()
    {
        var input = Input(0, 0, resources: new VisualizerResourceCatalog());
        Assert.Throws<InvalidOperationException>(() =>
            VisualizerFrameSequenceExporter.Export("sequence", [input]));
    }

    private static VisualizerFrameSequenceInput Input(
        int index,
        long timestamp,
        string sourceRevision = "session-revision-7",
        IVisualizerResourceProvider? resources = null)
    {
        var catalog = resources ?? CreateCatalog();
        var command = new VisualizerDrawCommand(
            new VisualizerResourceId(10),
            new VisualizerResourceId(20),
            Matrix4x4.Identity,
            3, 0, 0,
            VisualizerRepresentation.Near,
            entity: new VisualizerEntityId(101),
            partId: new VisualizerEntityPartId(1));
        var frame = new VisualizerFrame(
            new VisualizerView(new Vector3(0, 0, 5), Matrix4x4.Identity, Matrix4x4.Identity),
            [command]);
        return new VisualizerFrameSequenceInput(
            index, frame, catalog, "model-railway", "first-lap-session",
            sourceRevision, timestamp, TimeSpan.TicksPerSecond, "renderer-revision-12");
    }

    private static VisualizerResourceCatalog CreateCatalog()
    {
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(10), new VisualizerGeometry(1,
        [
            new VisualizerVertex(new Vector3(-1, -1, 0), Vector3.UnitZ, Vector2.Zero, Vector4.One),
            new VisualizerVertex(new Vector3(1, -1, 0), Vector3.UnitZ, Vector2.UnitX, Vector4.One),
            new VisualizerVertex(new Vector3(0, 1, 0), Vector3.UnitZ, Vector2.UnitY, Vector4.One)
        ], [0, 1, 2]));
        catalog.SetMaterial(new VisualizerResourceId(20), new VisualizerMaterial(1, Vector4.One));
        return catalog;
    }
    private static string ComputeSequenceDigest(
        byte[] unsignedManifestBytes,
        IReadOnlyList<VisualizerFrameSequenceFrame> frames)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(unsignedManifestBytes);
        foreach (var frame in frames)
        {
            byte[] length = BitConverter.GetBytes(frame.Content.Length);
            if (!BitConverter.IsLittleEndian)
                Array.Reverse(length);
            hash.AppendData(length);
            hash.AppendData(frame.Content.Span);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

}
