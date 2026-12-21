using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.Physics.Hydrodynamics;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GuiSvg;

var outputDirectory = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.GetFullPath("artifacts/shallow-water-renderer-proof");
Directory.CreateDirectory(outputDirectory);

const int width = 3;
const int height = 2;
const double cellWidthMeters = 2d;
const double cellHeightMeters = 3d;
const double timeStepSeconds = 0.002d;
var depthMeters = new[] { 0.3d, 0.2d, 0.1d, 0.25d, 0.15d, 0.05d };
var bedElevationMeters = new[] { 0d, 0.1d, 0.2d, 0.05d, 0.15d, 0.25d };

// Physics owns the solver and creates the immutable observation. This proof does not
// reimplement the hydrodynamics equations or deserialize a hand-authored substitute.
var basin = new BathymetricShallowWaterBasin2D(
    width, height, cellWidthMeters, cellHeightMeters, timeStepSeconds,
    depthMeters, bedElevationMeters);
var snapshot = basin.CaptureSnapshot();

Require(snapshot.Schema == BathymetricShallowWaterSnapshot2D.SchemaId, "Unexpected snapshot schema.");
Require(snapshot.ModelIdentity == BathymetricShallowWaterBasin2D.ModelIdentity, "Unexpected model identity.");
Require(snapshot.ModelVersion == BathymetricShallowWaterBasin2D.ModelVersion, "Unexpected model version.");
Require(snapshot.Width == width && snapshot.Height == height, "Snapshot dimensions changed.");
Require(snapshot.GridOrder == "row-major-y-then-x", "Snapshot row-major convention changed.");
Require(snapshot.CoordinateFrame == "basin-local-cell-centres", "Snapshot coordinate frame changed.");
Require(snapshot.DepthMeters.SequenceEqual(depthMeters), "Physics depth values changed.");
Require(snapshot.BedElevationMeters.SequenceEqual(bedElevationMeters), "Physics bed values changed.");
var expectedFreeSurfaceMeters = new[] { 0.3d, 0.3d, 0.3d, 0.3d, 0.3d, 0.3d };
Require(snapshot.FreeSurfaceElevationMeters.Count == expectedFreeSurfaceMeters.Length &&
    snapshot.FreeSurfaceElevationMeters.Zip(expectedFreeSurfaceMeters)
        .All(pair => Math.Abs(pair.First - pair.Second) < 1e-12),
    "Physics free-surface values changed.");
Require(Math.Abs(snapshot.WaterVolumeCubicMeters - 6.3d) < 1e-12, "Physics water-volume accounting changed.");

var catalog = new VisualizerResourceCatalog();
var geometryId = new RenderResourceId(1);
var vertices = new[]
{
    new VisualizerVertex(new Vector3(-0.5f, -0.5f, 0), Vector3.UnitZ, Vector2.Zero, Vector4.One),
    new VisualizerVertex(new Vector3( 0.5f, -0.5f, 0), Vector3.UnitZ, Vector2.UnitX, Vector4.One),
    new VisualizerVertex(new Vector3( 0.5f,  0.5f, 0), Vector3.UnitZ, Vector2.One, Vector4.One),
    new VisualizerVertex(new Vector3(-0.5f,  0.5f, 0), Vector3.UnitZ, Vector2.UnitY, Vector4.One)
};
var geometry = new VisualizerGeometry(1, vertices, [0u, 1u, 2u, 0u, 2u, 3u]);
catalog.SetGeometry(new VisualizerResourceId(geometryId.Value), geometry);

var commands = new List<RenderDrawCommand>();
var cellReports = new List<CellReport>();
var maxDepth = snapshot.DepthMeters.Max();
for (var y = 0; y < snapshot.Height; y++)
{
    for (var x = 0; x < snapshot.Width; x++)
    {
        var index = y * snapshot.Width + x;
        var depth = snapshot.DepthMeters[index];
        var normalized = maxDepth <= 0d ? 0d : depth / maxDepth;
        var color = new Vector4(
            0.04f + (float)(0.08d * normalized),
            0.35f + (float)(0.45d * normalized),
            0.62f + (float)(0.32d * normalized),
            1f);
        var materialId = new RenderResourceId((ulong)(10 + index));
        catalog.SetMaterial(new VisualizerResourceId(materialId.Value), new VisualizerMaterial(1, color));

        var centerX = (x - (snapshot.Width - 1) / 2f) * 0.48f;
        var centerY = ((snapshot.Height - 1) / 2f - y) * 0.72f;
        var transform = Matrix4x4.CreateScale(0.44f, 0.66f, 1f)
            * Matrix4x4.CreateTranslation(centerX, centerY, 0f);
        var entityId = new RenderEntityId((ulong)(1000 + index));
        commands.Add(new RenderDrawCommand(
            geometryId, materialId, transform,
            indexCount: 6, firstIndex: 0, baseVertex: 0,
            RendererRepresentation.Interactive, entity: entityId));
        cellReports.Add(new CellReport(
            x, y, index, entityId.Value, depth,
            snapshot.BedElevationMeters[index],
            snapshot.FreeSurfaceElevationMeters[index],
            snapshot.VelocityXMetersPerSecond[index],
            snapshot.VelocityYMetersPerSecond[index]));
    }
}

const string observerId = "shallow-water-observation";
const long observerRevision = 1;
const long captureRevision = 1;
var revisionToken = $"{snapshot.Schema}:step-{snapshot.StepCount}";
var rendererFrame = new RenderFrame(
    new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
    commands,
    snapshot.ModelIdentity,
    captureRevision,
    Array.Empty<RenderImageComposition>(),
    observerId,
    observerRevision,
    snapshot.CoordinateFrame,
    "m",
    revisionToken);

var adapter = new RendererFrameAdapter();
var adapted = adapter.AdaptWithProvenance(rendererFrame);
Require(adapted.Frame.Commands.Count == snapshot.Width * snapshot.Height,
    "Renderer-to-Visualize adapter changed the cell draw count.");
Require(adapted.HasSourceProvenance && adapted.SourceId == snapshot.ModelIdentity,
    "Renderer-to-Visualize adapter lost Physics model provenance.");
Require(adapted.HasSpatialProvenance && adapted.CoordinateFrame == snapshot.CoordinateFrame &&
    adapted.SpatialUnit == "m", "Renderer-to-Visualize adapter lost spatial provenance.");
Require(adapted.HasObserverProvenance && adapted.ObserverId == observerId,
    "Renderer-to-Visualize adapter lost observer provenance.");
for (var i = 0; i < adapted.Frame.Commands.Count; i++)
{
    Require(adapted.Frame.Commands[i].Entity.Value == rendererFrame.Commands[i].Entity.Value,
        $"Renderer-to-Visualize adapter changed cell identity at index {i}.");
    Require(adapted.Frame.Commands[i].IndexCount == rendererFrame.Commands[i].IndexCount,
        $"Renderer-to-Visualize adapter changed cell index range at index {i}.");
}

var svgPath = Path.Combine(outputDirectory, "physics-shallow-water.svg");
await using (var visualizer = new Visualizer(
    new GuiSvgVisualizerBackend(
        svgPath,
        backgroundColor: "#071421",
        gridColor: "#18344a",
        sceneLabel: "Physics shallow-water snapshot / Renderer -> Visualize -> GUI.SVG",
        drawGrid: true),
    catalog))
{
    var result = await visualizer.RenderAsync(adapted.Frame);
    Require(result.SubmittedDrawCount == snapshot.Width * snapshot.Height,
        "GUI.SVG did not receive every Physics cell draw command.");
}

var report = new
{
    evidence = "Physics CaptureSnapshot -> Renderer RenderFrame -> RendererFrameAdapter -> Visualizer -> GUI.SVG",
    backend = "CPU/SVG",
    gpuSubmission = false,
    authoritativeSource = new
    {
        snapshot.ModelIdentity,
        snapshot.ModelVersion,
        snapshot.Schema,
        snapshot.StepCount,
        snapshot.SimulationTimeSeconds,
        snapshot.WaterVolumeCubicMeters,
        snapshot.Width,
        snapshot.Height,
        snapshot.CellWidthMeters,
        snapshot.CellHeightMeters,
        snapshot.TimeStepSeconds,
        snapshot.GridOrder,
        snapshot.CoordinateFrame
    },
    provenance = new
    {
        adapted.SourceId,
        adapted.SourceRevision,
        adapted.SourceRevisionId,
        adapted.ObserverId,
        adapted.ObserverRevision,
        adapted.CoordinateFrame,
        adapted.SpatialUnit
    },
    fields = new
    {
        depthMeters = snapshot.DepthMeters,
        bedElevationMeters = snapshot.BedElevationMeters,
        freeSurfaceElevationMeters = snapshot.FreeSurfaceElevationMeters,
        velocityXMetersPerSecond = snapshot.VelocityXMetersPerSecond,
        velocityYMetersPerSecond = snapshot.VelocityYMetersPerSecond
    },
    cellReports,
    output = Path.GetFileName(svgPath),
    boundary = "The Physics solver owns the numerical state. This deterministic CPU/SVG proof visualizes one immutable snapshot; it does not advance the solver, submit GPU work, infer a world origin or vertical datum, or claim a live browser simulation."
};
var reportPath = Path.Combine(outputDirectory, "physics-shallow-water-report.json");
await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(report,
    new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
Console.WriteLine($"Rendered {commands.Count} Physics cells through Renderer -> Visualize -> GUI.SVG.");
Console.WriteLine($"SVG -> {svgPath}");
Console.WriteLine($"Report -> {reportPath}");

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

sealed record CellReport(
    int X, int Y, int RowMajorIndex, ulong EntityId,
    double DepthMeters, double BedElevationMeters, double FreeSurfaceElevationMeters,
    double VelocityXMetersPerSecond, double VelocityYMetersPerSecond);
