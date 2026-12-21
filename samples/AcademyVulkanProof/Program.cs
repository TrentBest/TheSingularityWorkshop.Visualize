using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Silk.NET.Vulkan;
using TheSingularityWorkshop.Experiences.ElementalWeaving;
using TheSingularityWorkshop.Experiences.ElementalWeaving.VisualizeIntegration;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize.GPU;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;

const int width = 256;
const int height = 256;

var recipe = new WeaveRecipe(
    "academy.presentation.fixture",
    1,
    "academy-forward",
    ElementalAspect.Soul,
    0UL,
    [WeavePhase.SustainedHold("ignite-pair", ElementalAspect.Fire, ElementalAspect.Soul, 100_000_000L)],
    300_000_000L,
    new StrainPolicy(0.8d, 0.98d, 0.05d, 0.2d));
var session = WeaveSession.Start(
    recipe,
    "cast-vulkan-proof-01",
    new CastingAdmissionObservation(0L, true, true));
session.Apply(new WeaveObservation(
    1L, "academy-forward", true, true, true, true,
    new WeaveContactObservation(ElementalAspect.Fire, true, true, false),
    new WeaveContactObservation(ElementalAspect.Soul, true, true, false)));
var sessionSnapshot = session.Apply(new WeaveObservation(
    50_000_001L, "academy-forward", true, true, true, true,
    new WeaveContactObservation(ElementalAspect.Fire, true, true, false),
    new WeaveContactObservation(ElementalAspect.Soul, true, true, false)));

var snapshot = AcademyPresentationSnapshot.Create(
    sessionSnapshot,
    MagicObserverProfile.Caster(ElementalAspect.Spirit),
    "academy-vulkan-observer",
    observerRevision: 3,
    sourceRevision: 42,
    sourceRevisionId: "academy-session-revision-42",
    guidanceContext: AcademyGuidanceContext.OnCampus);
var renderView = new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity);
var producer = AcademyRenderFrameFactory.Create(snapshot, renderView);
if (producer.VisibleRuneCount != 5 || producer.VisibleThreadCount != 2 || !producer.SphereVisible)
    throw new InvalidOperationException("The Academy fixture did not produce its expected visible rune/thread/sphere state.");

var rendererFrame = new RendererFrameAdapter().AdaptWithProvenance(producer.Frame);
if (!rendererFrame.HasSourceProvenance || !rendererFrame.HasObserverProvenance || !rendererFrame.HasSpatialProvenance ||
    rendererFrame.SourceRevision != snapshot.SourceRevision ||
    rendererFrame.SourceRevisionId != snapshot.SourceRevisionId ||
    rendererFrame.ObserverId != snapshot.ObserverId ||
    rendererFrame.ObserverRevision != snapshot.ObserverRevision ||
    rendererFrame.CoordinateFrame != snapshot.CoordinateFrameId ||
    rendererFrame.SpatialUnit != "meters")
    throw new InvalidOperationException("The Renderer → Visualize adapter lost Academy frame provenance.");

var plan = VisualizerFrameResourcePlanner.Plan(rendererFrame.Frame, producer.ResourceCatalog);
var workload = VisualizerFrameWorkloadEncoder.Encode(plan);
if (workload.Draws.Count != producer.CommandCount || workload.Draws.Count != 11)
    throw new InvalidOperationException($"Expected 11 ordered Academy draw ranges, found {workload.Draws.Count}.");
if (workload.Draws.Where(draw => !draw.Entity.IsValid || !draw.PartId.IsValid).Any())
    throw new InvalidOperationException("An Academy draw lost its semantic entity or part identity.");
for (var index = 0; index < workload.Draws.Count; index++)
{
    var source = rendererFrame.Frame.Commands[index];
    var packed = workload.Draws[index];
    if (packed.CommandIndex != index ||
        packed.Entity.Value != source.Entity.Value ||
        packed.PartId.Value != source.PartId.Value ||
        packed.Geometry.Value != source.Geometry.Value ||
        packed.Material.Value != source.Material.Value)
        throw new InvalidOperationException($"Academy draw identity/resource mapping changed at command {index}.");
}

var threadGroups = workload.Draws
    .Where(draw => draw.Geometry.Value == 4)
    .GroupBy(draw => draw.Entity.Value)
    .ToArray();
if (threadGroups.Length != 2 ||
    threadGroups.Any(group => group.Count() != 2 || group.Select(draw => draw.PartId.Value).Distinct().Count() != 2))
    throw new InvalidOperationException("The two Academy threads did not retain one entity with two distinct draw parts each.");

var shaderDirectory = Environment.GetEnvironmentVariable("VULKAN_SHADER_DIR")
    ?? throw new InvalidOperationException("VULKAN_SHADER_DIR must point to the compiled deterministic SPIR-V shaders.");
var vertexShader = await File.ReadAllBytesAsync(Path.Combine(shaderDirectory, "triangle.vert.spv"));
var fragmentShader = await File.ReadAllBytesAsync(Path.Combine(shaderDirectory, "triangle.frag.spv"));

var provider = new VulkanAdapterProvider();
var adapters = await provider.EnumerateAdaptersAsync();
var software = adapters.FirstOrDefault(adapter => adapter.Type == GpuAdapterType.Software)
    ?? throw new InvalidOperationException(
        $"The software Vulkan ICD was not enumerated. Adapters: {string.Join(", ", adapters.Select(adapter => $"{adapter.Name} ({adapter.Type})"))}");
await using var device = await VulkanGpuDevice.CreateGraphicsComputeAsync(software.AdapterId);
if (!device.Info.IsSoftware)
    throw new InvalidOperationException("The selected Vulkan adapter was not classified as software.");

await using var image = await device.CreateOffscreenColorImageAsync(width, height);
await device.TransitionOffscreenImageLayoutAsync(image, ImageLayout.ColorAttachmentOptimal);
var pixels = await device.RenderFrameAsync(image, workload, vertexShader, fragmentShader);
if (pixels.Length != checked(width * height * 4))
    throw new InvalidOperationException($"Unexpected Academy Vulkan readback length: {pixels.Length}.");

var rgba = NormalizeRgba8(pixels, image.Format);
var expectedRuneColors = new Dictionary<string, int>(StringComparer.Ordinal);
foreach (var materialId in rendererFrame.Frame.Commands
    .Where(command => command.Geometry.Value == 3)
    .Select(command => command.Material)
    .Distinct())
{
    if (!producer.ResourceCatalog.TryGetMaterial(materialId, out var material) || material is null)
        throw new InvalidOperationException($"Academy rune material {materialId.Value} disappeared before pixel verification.");
    var color = material.BaseColor;
    var red = ToUnorm8(color.X);
    var green = ToUnorm8(color.Y);
    var blue = ToUnorm8(color.Z);
    var matches = CountPixels(rgba, red, green, blue);
    var label = $"{materialId.Value}:{red},{green},{blue}";
    if (matches < 8)
        throw new InvalidOperationException($"Academy rune material {label} produced only {matches} matching pixels.");
    expectedRuneColors.Add(label, matches);
}
if (expectedRuneColors.Count != 5)
    throw new InvalidOperationException($"Expected five distinct rune material colors, found {expectedRuneColors.Count}.");

var artifactDirectory = Environment.GetEnvironmentVariable("ACADEMY_VULKAN_ARTIFACT_DIRECTORY")
    ?? "artifacts/academy-vulkan";
Directory.CreateDirectory(artifactDirectory);
var submissionPath = Path.Combine(artifactDirectory, "academy-frame-submission.json");
var submission = VisualizerFrameSubmissionExporter.Export(
    rendererFrame.Frame,
    producer.ResourceCatalog,
    new VisualizerFrameProvenance(
        rendererFrame.SourceId,
        rendererFrame.SourceRevision,
        rendererFrame.SourceRevisionId,
        rendererFrame.ObserverId,
        rendererFrame.ObserverRevision,
        rendererFrame.CoordinateFrame,
        rendererFrame.SpatialUnit));
await File.WriteAllTextAsync(submissionPath, submission + Environment.NewLine);
var rawPath = Path.Combine(artifactDirectory, "academy-frame.rgba");
var ppmPath = Path.Combine(artifactDirectory, "academy-frame.ppm");
await File.WriteAllBytesAsync(rawPath, pixels);
await File.WriteAllBytesAsync(ppmPath, EncodePpm(rgba, width, height));

var semanticEntities = new Dictionary<ulong, string>
{
    [StableId("academy:casting-plane")] = "academy:casting-plane",
    [StableId("academy:manifestation-sphere")] = "academy:manifestation-sphere"
};
var semanticParts = new Dictionary<ulong, string>
{
    [StableId("academy:casting-plane:part:surface")] = "surface",
    [StableId("academy:manifestation-sphere:part:sphere-body")] = "sphere-body"
};
foreach (var rune in snapshot.Runes.Where(value => value.Visible))
{
    semanticEntities[StableId(rune.SemanticId)] = rune.SemanticId;
    semanticParts[StableId($"{rune.SemanticId}:part:rune-anchor")] = "rune-anchor";
}
foreach (var thread in snapshot.Threads.Where(value => value.Visible))
{
    semanticEntities[StableId(thread.SemanticId)] = thread.SemanticId;
    semanticParts[StableId($"{thread.SemanticId}:part:hand-to-elbow")] = "hand-to-elbow";
    semanticParts[StableId($"{thread.SemanticId}:part:elbow-to-sphere")] = "elbow-to-sphere";
}
var drawManifest = workload.Draws.Select(draw => new
{
    draw.CommandIndex,
    semanticEntity = semanticEntities.GetValueOrDefault(draw.Entity.Value, "unmapped"),
    semanticPart = semanticParts.GetValueOrDefault(draw.PartId.Value, "unmapped"),
    entityId = draw.Entity.Value,
    partId = draw.PartId.Value,
    geometryId = draw.Geometry.Value,
    geometryRevision = draw.GeometryRevision,
    materialId = draw.Material.Value,
    materialRevision = draw.MaterialRevision,
    draw.FirstIndex,
    draw.IndexCount,
    draw.VertexOffset,
    draw.FirstInstance,
    draw.InstanceCount,
    representation = draw.Representation.ToString()
}).ToArray();
if (drawManifest.Any(draw => draw.semanticEntity == "unmapped" || draw.semanticPart == "unmapped"))
    throw new InvalidOperationException("The Academy proof manifest could not map every draw back to its semantic entity and part.");

var rawHash = Convert.ToHexString(SHA256.HashData(pixels)).ToLowerInvariant();
var ppmBytes = await File.ReadAllBytesAsync(ppmPath);
var manifest = new
{
    schema = "visualize.academy-frame-vulkan-proof.v1",
    evidenceClass = "SOFTWARE_VULKAN_ONLY",
    source = new
    {
        repository = "TrentBest/TheSingularityWorkshop.Experiences",
        commit = Environment.GetEnvironmentVariable("ACADEMY_SOURCE_COMMIT") ?? "unspecified",
        castId = snapshot.CastId,
        recipeId = snapshot.RecipeId,
        sourceId = rendererFrame.SourceId,
        revision = rendererFrame.SourceRevision,
        revisionId = rendererFrame.SourceRevisionId,
        observerId = rendererFrame.ObserverId,
        observerRevision = rendererFrame.ObserverRevision,
        coordinateFrame = rendererFrame.CoordinateFrame,
        spatialUnit = rendererFrame.SpatialUnit
    },
    consumer = new
    {
        repository = "TrentBest/TheSingularityWorkshop.Visualize",
        commit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "unspecified",
        adapter = "RendererFrameAdapter.AdaptWithProvenance",
        resolver = "VisualizerFrameResourcePlanner.Plan",
        encoder = "VisualizerFrameWorkloadEncoder.Encode",
        backendEntryPoint = "VulkanGpuDevice.RenderFrameAsync"
    },
    backend = new
    {
        adapter = software.Name,
        adapterId = software.AdapterId.ToString(),
        queueCapabilities = device.SelectedQueueCapabilities.ToString(),
        colorFormat = image.Format.ToString(),
        width,
        height
    },
    counts = new
    {
        visibleRunes = producer.VisibleRuneCount,
        visibleThreads = producer.VisibleThreadCount,
        sphereVisible = producer.SphereVisible,
        drawCommands = workload.Draws.Count,
        uniqueGeometryResources = plan.Geometries.Count,
        uniqueMaterialResources = plan.Materials.Count,
        uniqueInstanceRecords = workload.InstanceCount
    },
    draws = drawManifest,
    browserSubmission = new
    {
        file = Path.GetFileName(submissionPath),
        schema = VisualizerFrameSubmissionExporter.Schema,
        sourceId = rendererFrame.SourceId,
        sourceRevision = rendererFrame.SourceRevision,
        observerId = rendererFrame.ObserverId,
        observerRevision = rendererFrame.ObserverRevision,
        coordinateFrame = rendererFrame.CoordinateFrame,
        spatialUnit = rendererFrame.SpatialUnit,
        commandCount = rendererFrame.Frame.Commands.Count,
        totalIndices = rendererFrame.Frame.Commands.Sum(command => command.IndexCount)
    },
    pixels = new
    {
        rawFile = Path.GetFileName(rawPath),
        rawSha256 = rawHash,
        ppmFile = Path.GetFileName(ppmPath),
        ppmSha256 = Convert.ToHexString(SHA256.HashData(ppmBytes)).ToLowerInvariant(),
        expectedRuneColors = expectedRuneColors
    }
};
await File.WriteAllTextAsync(
    Path.Combine(artifactDirectory, "manifest.json"),
    JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);

Console.WriteLine($"ACADEMY_RENDERER_TO_VISUALIZE_DRAWS={workload.Draws.Count}:ORDERED:ENTITY_PART_IDENTITY_PRESERVED");
Console.WriteLine($"ACADEMY_RUNE_PIXEL_PROOF={expectedRuneColors.Count}:FIVE_DISTINCT_MATERIAL_COLORS");
Console.WriteLine($"ACADEMY_BROWSER_SUBMISSION={submissionPath}:11_ORDERED_COMMANDS");
Console.WriteLine($"ACADEMY_VULKAN_PIXEL_PROOF={width}x{height}:SOFTWARE_VULKAN_ONLY");
Console.WriteLine($"ACADEMY_PIXEL_SHA256={rawHash}");
Console.WriteLine($"ACADEMY_ARTIFACTS={artifactDirectory}");

static byte[] NormalizeRgba8(byte[] pixels, Format format)
{
    if (pixels.Length % 4 != 0)
        throw new ArgumentException("RGBA readback data must contain complete four-byte pixels.", nameof(pixels));
    var rgba = pixels.ToArray();
    if (format == Format.B8G8R8A8Unorm)
    {
        for (var offset = 0; offset < rgba.Length; offset += 4)
            (rgba[offset], rgba[offset + 2]) = (rgba[offset + 2], rgba[offset]);
    }
    else if (format != Format.R8G8B8A8Unorm)
    {
        throw new NotSupportedException($"Unsupported Academy pixel format '{format}'.");
    }
    return rgba;
}

static byte ToUnorm8(float value) => checked((byte)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f));

static int CountPixels(byte[] rgba, byte red, byte green, byte blue)
{
    var count = 0;
    for (var offset = 0; offset < rgba.Length; offset += 4)
    {
        if (rgba[offset] == red && rgba[offset + 1] == green &&
            rgba[offset + 2] == blue && rgba[offset + 3] == 255)
            count++;
    }
    return count;
}

static byte[] EncodePpm(byte[] rgba, int width, int height)
{
    using var output = new MemoryStream();
    var header = Encoding.ASCII.GetBytes($"P6\n{width} {height}\n255\n");
    output.Write(header);
    for (var offset = 0; offset < rgba.Length; offset += 4)
    {
        output.WriteByte(rgba[offset]);
        output.WriteByte(rgba[offset + 1]);
        output.WriteByte(rgba[offset + 2]);
    }
    return output.ToArray();
}

static ulong StableId(string value)
{
    const ulong offset = 14695981039346656037UL;
    const ulong prime = 1099511628211UL;
    var hash = offset;
    foreach (var item in Encoding.UTF8.GetBytes(value))
    {
        hash ^= item;
        hash = unchecked(hash * prime);
    }
    return hash == 0 ? 1UL : hash;
}
