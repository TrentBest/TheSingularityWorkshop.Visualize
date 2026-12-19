using System.Numerics;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

var outputPath = args.Length > 0
    ? args[0]
    : Path.Combine("artifacts", "visualizer-frame-submission.json");
var outputDirectory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
if (!string.IsNullOrEmpty(outputDirectory))
    Directory.CreateDirectory(outputDirectory);

var geometryId = new VisualizerResourceId(101);
var resources = new VisualizerResourceCatalog();
resources.SetGeometry(geometryId, new VisualizerGeometry(
    revision: 1,
    vertices:
    [
        new VisualizerVertex(new Vector3(-0.72f, -0.62f, 0), Vector3.UnitZ, Vector2.Zero, Vector4.One),
        new VisualizerVertex(new Vector3(0.72f, -0.62f, 0), Vector3.UnitZ, Vector2.UnitX, Vector4.One),
        new VisualizerVertex(new Vector3(0, 0.72f, 0), Vector3.UnitZ, Vector2.UnitY, Vector4.One)
    ],
    indices: [0, 1, 2]));

var materialIds = new[]
{
    new VisualizerResourceId(201),
    new VisualizerResourceId(202),
    new VisualizerResourceId(203)
};
resources.SetMaterial(materialIds[0], new VisualizerMaterial(
    revision: 1, baseColor: new Vector4(0.12f, 0.68f, 0.86f, 1f)));
resources.SetMaterial(materialIds[1], new VisualizerMaterial(
    revision: 1, baseColor: new Vector4(0.88f, 0.32f, 0.18f, 1f), isDoubleSided: true));
resources.SetMaterial(materialIds[2], new VisualizerMaterial(
    revision: 1, baseColor: new Vector4(0.58f, 0.42f, 0.92f, 0.35f), isDoubleSided: true));

var frame = new VisualizerFrame(
    new VisualizerView(
        new Vector3(0, 0, 3),
        Matrix4x4.Identity,
        Matrix4x4.Identity),
    [
        new VisualizerDrawCommand(
            geometryId, materialIds[0], Matrix4x4.CreateTranslation(-0.28f, 0f, 0.38f),
            indexCount: 3, firstIndex: 0, baseVertex: 0,
            VisualizerRepresentation.Interactive, instances: default, instanceCount: 1, firstInstance: 0,
            entity: new VisualizerEntityId(1001), partId: new VisualizerEntityPartId(1)),
        new VisualizerDrawCommand(
            geometryId, materialIds[1], Matrix4x4.CreateTranslation(0.28f, 0f, 0.18f),
            indexCount: 3, firstIndex: 0, baseVertex: 0,
            VisualizerRepresentation.Interactive, instances: default, instanceCount: 1, firstInstance: 0,
            entity: new VisualizerEntityId(1002), partId: new VisualizerEntityPartId(2)),
        new VisualizerDrawCommand(
            geometryId, materialIds[2], Matrix4x4.CreateTranslation(0f, 0f, 0.08f),
            indexCount: 3, firstIndex: 0, baseVertex: 0,
            VisualizerRepresentation.Interactive, instances: default, instanceCount: 1, firstInstance: 0,
            entity: new VisualizerEntityId(1003), partId: new VisualizerEntityPartId(3))
    ]);

var json = VisualizerFrameSubmissionExporter.Export(
    frame,
    resources,
    new VisualizerFrameProvenance(
        "visualize.browser-frame-proof",
        sourceRevision: 2,
        sourceRevisionId: "visualize.browser-frame-proof:2"));

await File.WriteAllTextAsync(outputPath, json);
Console.WriteLine($"EXPORTED_VISUALIZER_FRAME={Path.GetFullPath(outputPath)}");
Console.WriteLine("SOURCE=visualize.browser-frame-proof@2 COMMANDS=3 DEPTH_TESTED=TRUE");
