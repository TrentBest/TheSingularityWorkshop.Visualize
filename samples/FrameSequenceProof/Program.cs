using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.Visualize;

var output = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.Combine(Environment.CurrentDirectory, "generated");
Directory.CreateDirectory(output);

var resources = new VisualizerResourceCatalog();
var rectangle = new VisualizerResourceId(1);
resources.SetGeometry(rectangle, new VisualizerGeometry(1,
[
    new VisualizerVertex(new Vector3(-0.5f, -0.5f, 0), Vector3.UnitZ, Vector2.Zero, Vector4.One),
    new VisualizerVertex(new Vector3(0.5f, -0.5f, 0), Vector3.UnitZ, Vector2.UnitX, Vector4.One),
    new VisualizerVertex(new Vector3(0.5f, 0.5f, 0), Vector3.UnitZ, Vector2.One, Vector4.One),
    new VisualizerVertex(new Vector3(-0.5f, 0.5f, 0), Vector3.UnitZ, Vector2.UnitY, Vector4.One)
], [0, 1, 2, 0, 2, 3]));

var materials = new[]
{
    new VisualizerResourceId(10),
    new VisualizerResourceId(11),
    new VisualizerResourceId(12),
    new VisualizerResourceId(13)
};
resources.SetMaterial(materials[0], new VisualizerMaterial(1, new Vector4(0.16f, 0.19f, 0.24f, 1f)));
resources.SetMaterial(materials[1], new VisualizerMaterial(1, new Vector4(0.82f, 0.25f, 0.13f, 1f)));
resources.SetMaterial(materials[2], new VisualizerMaterial(1, new Vector4(0.16f, 0.42f, 0.72f, 1f)));
resources.SetMaterial(materials[3], new VisualizerMaterial(1, new Vector4(0.86f, 0.72f, 0.28f, 1f)));

var inputs = new List<VisualizerFrameSequenceInput>();
for (var index = 0; index < 5; index++)
{
    var movement = -0.38f + index * 0.19f;
    var commands = new List<VisualizerDrawCommand>
    {
        Draw(materials[0], Matrix4x4.CreateScale(1.65f, 0.055f, 1f) * Matrix4x4.CreateTranslation(0, -0.58f, 0.2f), 100),
        Draw(materials[0], Matrix4x4.CreateScale(1.65f, 0.055f, 1f) * Matrix4x4.CreateTranslation(0, -0.76f, 0.2f), 101),
        Draw(materials[1], Matrix4x4.CreateScale(0.30f, 0.27f, 1f) * Matrix4x4.CreateTranslation(movement - 0.34f, -0.22f, 0.1f), 200),
        Draw(materials[2], Matrix4x4.CreateScale(0.31f, 0.24f, 1f) * Matrix4x4.CreateTranslation(movement + 0.02f, -0.235f, 0.1f), 201),
        Draw(materials[3], Matrix4x4.CreateScale(0.23f, 0.21f, 1f) * Matrix4x4.CreateTranslation(movement + 0.36f, -0.25f, 0.1f), 202)
    };
    var frame = new VisualizerFrame(
        new VisualizerView(new Vector3(0, 0, 3), Matrix4x4.Identity, Matrix4x4.Identity),
        commands);
    inputs.Add(new VisualizerFrameSequenceInput(
        index, frame, resources, "visualize.frame-sequence-proof",
        "pages-authored-fixture-session", "authored-fixture-revision-1",
        index * TimeSpan.TicksPerSecond, TimeSpan.TicksPerSecond,
        "visualize-svg-backend-fixture-v1"));
}

var artifact = VisualizerFrameSequenceExporter.Export(
    "visualize-frame-sequence-proof", inputs, width: 960, height: 540, background: "#101827");
for (var i = 0; i < artifact.Frames.Count; i++)
{
    var frame = artifact.Frames[i];
    await File.WriteAllBytesAsync(Path.Combine(output, $"frame-{i:D3}.svg"), frame.Content.ToArray());
}
await File.WriteAllTextAsync(Path.Combine(output, "manifest.json"), artifact.ManifestJson);
Console.WriteLine($"FRAME_SEQUENCE={artifact.SequenceId} FRAMES={artifact.Frames.Count} SHA256={artifact.SequenceSha256}");

VisualizerDrawCommand Draw(VisualizerResourceId material, Matrix4x4 transform, ulong entityId) =>
    new(rectangle, material, transform, 6, 0, 0, VisualizerRepresentation.Near,
        entity: new VisualizerEntityId(entityId), partId: new VisualizerEntityPartId(1));
