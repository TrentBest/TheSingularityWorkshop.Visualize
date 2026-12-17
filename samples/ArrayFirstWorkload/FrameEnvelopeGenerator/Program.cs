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
var materialId = new VisualizerResourceId(201);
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
resources.SetMaterial(materialId, new VisualizerMaterial(
    revision: 1,
    baseColor: new Vector4(0.12f, 0.68f, 0.86f, 1f)));

var frame = new VisualizerFrame(
    new VisualizerView(
        new Vector3(0, 0, 3),
        Matrix4x4.Identity,
        Matrix4x4.Identity),
    [
        new VisualizerDrawCommand(
            geometryId,
            materialId,
            Matrix4x4.Identity,
            indexCount: 3,
            firstIndex: 0,
            baseVertex: 0,
            VisualizerRepresentation.Interactive,
            instances: default,
            instanceCount: 1,
            firstInstance: 0,
            entity: new VisualizerEntityId(1001),
            partId: new VisualizerEntityPartId(1))
    ]);

var json = VisualizerFrameSubmissionExporter.Export(
    frame,
    resources,
    new VisualizerFrameProvenance(
        "visualize.browser-frame-proof",
        sourceRevision: 1,
        sourceRevisionId: "visualize.browser-frame-proof:1"));

await File.WriteAllTextAsync(outputPath, json);
Console.WriteLine($"EXPORTED_VISUALIZER_FRAME={Path.GetFullPath(outputPath)}");
Console.WriteLine($"SOURCE=visualize.browser-frame-proof@1 ENTITY=1001 PART=1 DRAW=3_INDICES");
