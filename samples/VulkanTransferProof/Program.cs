using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.IO.Compression;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.SingularityLaboratories.SampleProjection;

var laboratoryFixture = LoadLaboratoryFixture();
var specimenPath = Environment.GetEnvironmentVariable("LABORATORY_SPECIMEN_PATH")
    ?? throw new InvalidOperationException("LABORATORY_SPECIMEN_PATH must point to the checked-out Laboratories specimen manifest.");
var sourceSnapshot = LaboratorySceneSourceProjection.Create(File.ReadAllBytes(specimenPath));
Console.WriteLine($"LABORATORY_SPECIMEN={laboratoryFixture.FixtureId}:EDUCATIONAL_MODEL_FIXTURE");
Console.WriteLine($"LABORATORY_SEMANTIC_ENTITIES={string.Join(',', laboratoryFixture.SemanticIds)}");
var proofArtifactsDirectory = Environment.GetEnvironmentVariable("LABORATORY_SCENE_ARTIFACT_DIRECTORY") ?? "artifacts/laboratory-scene";
Directory.CreateDirectory(proofArtifactsDirectory);

var provider = new VulkanAdapterProvider();
var adapters = await provider.EnumerateAdaptersAsync();
var software = adapters.FirstOrDefault(adapter => adapter.Type == GpuAdapterType.Software)
    ?? throw new InvalidOperationException(
        $"The software Vulkan ICD was not enumerated. Adapters: {string.Join(", ", adapters.Select(adapter => $"{adapter.Name} ({adapter.Type})"))}");

Console.WriteLine($"SOFTWARE_VULKAN_ADAPTER={software.Name}");
Console.WriteLine($"ADAPTER_ID={software.AdapterId}");

await using var device = await VulkanGpuDevice.CreateGraphicsComputeAsync(software.AdapterId);
if (!device.Info.IsSoftware)
    throw new InvalidOperationException("The selected Vulkan adapter was not classified as software.");
if (!device.SupportsCompute)
    throw new InvalidOperationException("The selected Vulkan queue family does not expose compute capability.");
Console.WriteLine($"SELECTED_QUEUE_CAPABILITIES={device.SelectedQueueCapabilities}");

var offscreenColorFormat = device.SelectOffscreenColorFormat();
Console.WriteLine($"OFFSCREEN_COLOR_FORMAT={offscreenColorFormat}");

await using (var offscreenImage = await device.CreateOffscreenColorImageAsync(64, 64))
{
    if (offscreenImage.Width != 64 || offscreenImage.Height != 64 || offscreenImage.IsDisposed)
        throw new InvalidOperationException("Vulkan offscreen image metadata or lifetime check failed.");
    Console.WriteLine($"OFFSCREEN_IMAGE_CREATED={offscreenImage.Width}x{offscreenImage.Height}:{offscreenImage.Format}");
    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal);
    if (offscreenImage.CurrentLayout != Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal)
        throw new InvalidOperationException("Vulkan image did not publish the completed color-attachment layout.");
    Console.WriteLine($"OFFSCREEN_LAYOUT={offscreenImage.CurrentLayout}");

    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.TransferSrcOptimal);
    if (offscreenImage.CurrentLayout != Silk.NET.Vulkan.ImageLayout.TransferSrcOptimal)
        throw new InvalidOperationException("Vulkan image did not publish the completed transfer-source layout.");
    Console.WriteLine($"OFFSCREEN_LAYOUT={offscreenImage.CurrentLayout}");

    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal);
    if (offscreenImage.CurrentLayout != Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal)
        throw new InvalidOperationException("Vulkan image did not return to the color-attachment layout.");
    Console.WriteLine($"OFFSCREEN_LAYOUT={offscreenImage.CurrentLayout}");

    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.TransferDstOptimal);
    await device.ClearOffscreenImageAsync(offscreenImage, new System.Numerics.Vector4(1f, 0f, 1f, 1f));
    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.TransferSrcOptimal);
    var pixels = await device.ReadbackOffscreenImageAsync(offscreenImage);
    if (pixels.Length != 64 * 64 * 4)
        throw new InvalidOperationException($"Unexpected Vulkan image readback size: {pixels.Length}.");
    for (var pixel = 0; pixel < pixels.Length; pixel += 4)
    {
        if (pixels[pixel] != 255 || pixels[pixel + 1] != 0 ||
            pixels[pixel + 2] != 255 || pixels[pixel + 3] != 255)
            throw new InvalidOperationException($"Vulkan clear pixel mismatch at byte offset {pixel}: " +
                $"{pixels[pixel]},{pixels[pixel + 1]},{pixels[pixel + 2]},{pixels[pixel + 3]}.");
    }
    Console.WriteLine($"GPU_CLEAR_PIXEL_PROOF={offscreenImage.Width}x{offscreenImage.Height}:MAGENTA:ALL_PIXELS_MATCH");
    Console.WriteLine($"OFFSCREEN_LAYOUT={offscreenImage.CurrentLayout}");

    var geometry = new VisualizerGeometry(
        1,
        [
            new VisualizerVertex(new Vector3(-0.22f, -0.3f, 0f), Vector3.Zero, Vector2.Zero, Vector4.One),
            new VisualizerVertex(new Vector3(0.22f, -0.3f, 0f), Vector3.Zero, Vector2.Zero, Vector4.One),
            new VisualizerVertex(new Vector3(0f, 0.3f, 0f), Vector3.Zero, Vector2.Zero, Vector4.One)
        ],
        [0u, 1u, 2u]);
    var material = new VisualizerMaterial(1, Vector4.One);
    var leftNear = new VisualizerInstance(
        new Matrix4x4(
            0.8f, 0.15f, 0f, 0f,
            -0.1f, 0.9f, 0f, 0f,
            0f, 0f, 1f, 0f,
            -0.35f, 0f, 0.2f, 1f),
        new Vector4(1f, 0f, 0f, 1f));
    var rightNear = new VisualizerInstance(
        Matrix4x4.CreateTranslation(0.35f, 0f, 0.2f),
        new Vector4(0f, 1f, 0f, 1f));
    var leftFar = new VisualizerInstance(
        Matrix4x4.CreateTranslation(-0.35f, 0f, 0.8f),
        new Vector4(0f, 0f, 1f, 1f));
    var instanceBuffer = new VisualizerInstanceBuffer(
        1,
        [
            // Sentinel record: FirstInstance=1 must skip this yellow instance.
            new VisualizerInstance(Matrix4x4.CreateTranslation(0f, 0f, 0f), new Vector4(1f, 1f, 0f, 1f)),
            leftNear,
            rightNear,
            // The farther blue triangle is submitted after the near red triangle.
            leftFar
        ]);
    var (workload, rendererHandoff) = EncodeSceneWorkload(geometry, material, instanceBuffer, sourceSnapshot, laboratoryFixture.SemanticIds, [1, 2, 3]);
    if (workload.InstanceCount != 3 ||
        workload.Instances.Length != 3 * VisualizerWorkloadEncoder.InstanceStrideBytes)
        throw new InvalidOperationException("The non-zero FirstInstance range was not compacted into exactly three 80-byte instance records.");

    var shaderDirectory = Environment.GetEnvironmentVariable("VULKAN_SHADER_DIR")
        ?? throw new InvalidOperationException("VULKAN_SHADER_DIR must point to the compiled deterministic SPIR-V shaders.");
    var vertexShader = await File.ReadAllBytesAsync(Path.Combine(shaderDirectory, "triangle.vert.spv"));
    var fragmentShader = await File.ReadAllBytesAsync(Path.Combine(shaderDirectory, "triangle.frag.spv"));
    var computeShader = await File.ReadAllBytesAsync(Path.Combine(shaderDirectory, "instance-tint.comp.spv"));

    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal);
    var drawPixels = await device.RenderIndexedAsync(
        offscreenImage, workload, vertexShader, fragmentShader);
    var leftCenterOffset = (32 * 64 + 21) * 4;
    var rightCenterOffset = (32 * 64 + 43) * 4;
    var cornerOffset = (2 * 64 + 2) * 4;
    var expectedRed = offscreenImage.Format == Silk.NET.Vulkan.Format.B8G8R8A8Unorm
        ? new byte[] { 0, 0, 255, 255 }
        : new byte[] { 255, 0, 0, 255 };
    var expectedGreen = new byte[] { 0, 255, 0, 255 };
    if (!drawPixels.AsSpan(leftCenterOffset, 4).SequenceEqual(expectedRed))
        throw new InvalidOperationException(
            $"Indexed instanced left pixel mismatch: {string.Join(',', drawPixels.AsSpan(leftCenterOffset, 4).ToArray())}.");
    if (!drawPixels.AsSpan(rightCenterOffset, 4).SequenceEqual(expectedGreen))
        throw new InvalidOperationException(
            $"Indexed instanced right pixel mismatch: {string.Join(',', drawPixels.AsSpan(rightCenterOffset, 4).ToArray())}.");
    if (drawPixels[cornerOffset] != 0 || drawPixels[cornerOffset + 1] != 0 ||
        drawPixels[cornerOffset + 2] != 0 || drawPixels[cornerOffset + 3] != 255)
        throw new InvalidOperationException(
            $"Indexed instanced background pixel mismatch: {string.Join(',', drawPixels.AsSpan(cornerOffset, 4).ToArray())}.");
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "indexed-instanced.rgba"), drawPixels);
    var indexedInstancedRgba = NormalizeRgba8(drawPixels, offscreenImage.Format);
    var indexedInstancedPng = EncodePngRgba8(indexedInstancedRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    ValidatePngRgba8(indexedInstancedPng, indexedInstancedRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "indexed-instanced.png"), indexedInstancedPng);
    Console.WriteLine($"INDEXED_INSTANCED_DRAW_PIXEL_PROOF={offscreenImage.Width}x{offscreenImage.Height}:LEFT_RED:RIGHT_GREEN:CORNER_BLACK");
    Console.WriteLine("INSTANCE_RANGE_PROOF=FIRST_INSTANCE_1:COUNT_3:80_BYTE_ROW_MAJOR:ONE_DRAW");

    // Exercise the new frame-level packer and multi-draw Vulkan submission with two
    // independently identified commands sharing one geometry resource.
    var frameResources = new VisualizerResourceCatalog();
    frameResources.SetGeometry(new VisualizerResourceId(101), geometry);
    frameResources.SetMaterial(new VisualizerResourceId(201),
        new VisualizerMaterial(1, new Vector4(1f, 0f, 0f, 1f)));
    frameResources.SetMaterial(new VisualizerResourceId(202),
        new VisualizerMaterial(1, new Vector4(0f, 1f, 0f, 1f)));
    var multiDrawFrame = new VisualizerFrame(
        new VisualizerView(new Vector3(-0.25f, 0f, 0f), Matrix4x4.CreateTranslation(0.25f, 0f, 0f), Matrix4x4.Identity),
        [
            new VisualizerDrawCommand(
                new VisualizerResourceId(101), new VisualizerResourceId(201),
                Matrix4x4.CreateTranslation(-0.35f, 0f, 0.2f), 3, 0, 0,
                VisualizerRepresentation.Near, default, 1, 0,
                new VisualizerEntityId(501), new VisualizerEntityPartId(1501)),
            new VisualizerDrawCommand(
                new VisualizerResourceId(101), new VisualizerResourceId(202),
                Matrix4x4.CreateTranslation(0.35f, 0f, 0.2f), 3, 0, 0,
                VisualizerRepresentation.Near, default, 1, 0,
                new VisualizerEntityId(502), new VisualizerEntityPartId(1502))
        ]);
    var multiDrawPlan = VisualizerFrameResourcePlanner.Plan(multiDrawFrame, frameResources);
    var multiDrawWorkload = VisualizerFrameWorkloadEncoder.Encode(multiDrawPlan);
    if (multiDrawWorkload.Draws.Count != 2 ||
        multiDrawWorkload.VertexCount != 3 ||
        multiDrawWorkload.Draws[0].Entity.Value != 501 ||
        multiDrawWorkload.Draws[1].Entity.Value != 502 ||
        multiDrawWorkload.Draws[0].CommandIndex != 0 ||
        multiDrawWorkload.Draws[1].CommandIndex != 1)
        throw new InvalidOperationException("The two-command frame did not preserve shared geometry, identity, and order.");

    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal);
    var multiDrawPixels = await device.RenderFrameAsync(
        offscreenImage, multiDrawWorkload, vertexShader, fragmentShader);
    var frameLeftCenterOffset = (32 * 64 + 29) * 4;
    var frameRightCenterOffset = (32 * 64 + 51) * 4;
    if (!multiDrawPixels.AsSpan(frameLeftCenterOffset, 4).SequenceEqual(expectedRed))
        throw new InvalidOperationException(
            $"Multi-draw left pixel mismatch after frame view transform: {string.Join(',', multiDrawPixels.AsSpan(frameLeftCenterOffset, 4).ToArray())}.");
    if (!multiDrawPixels.AsSpan(frameRightCenterOffset, 4).SequenceEqual(expectedGreen))
        throw new InvalidOperationException(
            $"Multi-draw right pixel mismatch after frame view transform: {string.Join(',', multiDrawPixels.AsSpan(frameRightCenterOffset, 4).ToArray())}.");
    if (multiDrawPixels[cornerOffset] != 0 || multiDrawPixels[cornerOffset + 1] != 0 ||
        multiDrawPixels[cornerOffset + 2] != 0 || multiDrawPixels[cornerOffset + 3] != 255)
        throw new InvalidOperationException("Multi-draw background pixel was not opaque black.");
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "frame-multi-draw.rgba"), multiDrawPixels);
    var multiDrawRgba = NormalizeRgba8(multiDrawPixels, offscreenImage.Format);
    var multiDrawPng = EncodePngRgba8(multiDrawRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    ValidatePngRgba8(multiDrawPng, multiDrawRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "frame-multi-draw.png"), multiDrawPng);
    Console.WriteLine("FRAME_MULTI_DRAW_PIXEL_PROOF=64x64:LEFT_RED:RIGHT_GREEN:SHARED_GEOMETRY:2_ORDERED_DRAWS");
    Console.WriteLine("FRAME_VIEW_TRANSFORM_PROOF=TRANSLATE_X_0.25:PIXEL_POSITIONS_SHIFTED");


    // The compute stage rewrites the first selected instance tint in-place.
    // The following graphics draw must consume that same storage/vertex buffer.
    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal);
    var computedPixels = await device.RenderIndexedWithComputeAsync(
        offscreenImage, workload, computeShader, vertexShader, fragmentShader);
    var expectedMagenta = new byte[] { 255, 0, 255, 255 };
    if (!computedPixels.AsSpan(leftCenterOffset, 4).SequenceEqual(expectedMagenta))
        throw new InvalidOperationException(
            $"Compute-to-render left pixel mismatch: {string.Join(',', computedPixels.AsSpan(leftCenterOffset, 4).ToArray())}.");
    if (!computedPixels.AsSpan(rightCenterOffset, 4).SequenceEqual(expectedGreen))
        throw new InvalidOperationException(
            $"Compute-to-render right pixel mismatch: {string.Join(',', computedPixels.AsSpan(rightCenterOffset, 4).ToArray())}.");
    if (computedPixels[cornerOffset] != 0 || computedPixels[cornerOffset + 1] != 0 ||
        computedPixels[cornerOffset + 2] != 0 || computedPixels[cornerOffset + 3] != 255)
        throw new InvalidOperationException("Compute-to-render background pixel was not opaque black.");
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "compute-to-render.rgba"), computedPixels);
    var computeToRenderRgba = NormalizeRgba8(computedPixels, offscreenImage.Format);
    var computeToRenderPng = EncodePngRgba8(computeToRenderRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    ValidatePngRgba8(computeToRenderPng, computeToRenderRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "compute-to-render.png"), computeToRenderPng);
    Console.WriteLine("COMPUTE_TO_RENDER_PIXEL_PROOF=64x64:COMPUTE_MAGENTA_INSTANCE:VERTEX_INPUT_CONSUMED:SAME_QUEUE");

    // Reverse the overlapping near/far instances. The same red surface must win
    // even when it is submitted after the farther blue surface.
    var reversedInstances = new VisualizerInstanceBuffer(
        2,
        [
            new VisualizerInstance(Matrix4x4.CreateTranslation(0f, 0f, 0f), new Vector4(1f, 1f, 0f, 1f)),
            leftFar,
            rightNear,
            leftNear
        ]);
    var reversedWorkload = EncodeSceneWorkload(geometry, material, reversedInstances, sourceSnapshot, laboratoryFixture.SemanticIds.Reverse().ToArray(), [1, 2, 3]).Workload;
    await device.TransitionOffscreenImageLayoutAsync(offscreenImage, Silk.NET.Vulkan.ImageLayout.ColorAttachmentOptimal);
    var reversedPixels = await device.RenderIndexedAsync(
        offscreenImage, reversedWorkload, vertexShader, fragmentShader);
    if (!reversedPixels.AsSpan(leftCenterOffset, 4).SequenceEqual(expectedRed))
        throw new InvalidOperationException(
            $"Depth order-reversal proof failed; near red pixel was {string.Join(',', reversedPixels.AsSpan(leftCenterOffset, 4).ToArray())}.");
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "depth-order-reversed.rgba"), reversedPixels);
    var depthOrderReversedRgba = NormalizeRgba8(reversedPixels, offscreenImage.Format);
    var depthOrderReversedPng = EncodePngRgba8(depthOrderReversedRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    ValidatePngRgba8(depthOrderReversedPng, depthOrderReversedRgba, checked((int)offscreenImage.Width), checked((int)offscreenImage.Height));
    await File.WriteAllBytesAsync(Path.Combine(proofArtifactsDirectory, "depth-order-reversed.png"), depthOrderReversedPng);
    Console.WriteLine("DEPTH_TEST_PIXEL_PROOF=64x64:NEAR_RED_OCCLUDES_FAR_BLUE:ORDER_INDEPENDENT");

    using var workloadHasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    workloadHasher.AppendData(workload.Vertices);
    workloadHasher.AppendData(workload.Indices);
    workloadHasher.AppendData(workload.Instances);
    var workloadSha256 = Convert.ToHexString(workloadHasher.GetHashAndReset()).ToLowerInvariant();
    var manifest = new
    {
        schema = "visualize.laboratory-scene-proof.v1",
        source = new
        {
            repository = "TrentBest/TheSingularityWorkshop.SingularityLaboratories",
            branch = "development",
            specimenSha256 = laboratoryFixture.SpecimenSha256,
            sourceRevision = sourceSnapshot.SourceRevision,
            sourceRevisionId = sourceSnapshot.SourceRevisionId,
            fixtureId = laboratoryFixture.FixtureId,
            fixtureVersion = laboratoryFixture.FixtureVersion,
            facilityId = laboratoryFixture.FacilityId,
            facilityVersion = laboratoryFixture.FacilityVersion,
            experimentId = laboratoryFixture.ExperimentId,
            experimentVersion = laboratoryFixture.ExperimentVersion,
            modelId = laboratoryFixture.ModelId,
            modelVersion = laboratoryFixture.ModelVersion
        },
        provenance = new
        {
            sourceModelAdapter = "src/Laboratory.PhysicsAdapter/ElectricalThermalCouplingModel.cs",
            sourceTest = "tests/SingularityLaboratories.Tests/ElectricalThermalCouplingModelTests.cs"
        },
        evidenceClass = "SOFTWARE_VULKAN_ONLY",
        scientificStatus = "illustrative-model-output-not-physical-measurement",
        sourceCommit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "local",
        workflowRunId = Environment.GetEnvironmentVariable("GITHUB_RUN_ID") ?? "local",
        workflowRunAttempt = Environment.GetEnvironmentVariable("GITHUB_RUN_ATTEMPT") ?? "1",
        adapter = new { name = software.Name, type = software.Type.ToString(), queueCapabilities = device.SelectedQueueCapabilities.ToString() },
        scene = new
        {
            id = $"laboratory-specimen:{laboratoryFixture.FixtureId}",
            revision = sourceSnapshot.SourceRevision,
            rendererHandoff = new
            {
                sourceId = rendererHandoff.SourceId,
                sourceRevision = rendererHandoff.SourceRevision,
                sourceRevisionId = rendererHandoff.SourceRevisionId,
                firstObserverPosition = rendererHandoff.FirstObserverPosition,
                firstObserverRepresentations = rendererHandoff.FirstObserverRepresentations,
                firstObserverIndexWork = rendererHandoff.FirstObserverIndexWork,
                movedObserverPosition = rendererHandoff.MovedObserverPosition,
                movedObserverRepresentations = rendererHandoff.MovedObserverRepresentations,
                movedObserverIndexWork = rendererHandoff.MovedObserverIndexWork,
                observerMovementChangedSelection = rendererHandoff.ObserverMovementChangedSelection
            },
            semanticMappings = rendererHandoff.SemanticMappings
        },
        workload = new
        {
            vertexBytes = workload.Vertices.Length,
            indexBytes = workload.Indices.Length,
            instanceBytes = workload.Instances.Length,
            instanceCount = workload.InstanceCount,
            sha256 = workloadSha256
        },
        pixelReadback = new
        {
            width = offscreenImage.Width,
            height = offscreenImage.Height,
            format = offscreenImage.Format.ToString(),
            indexedInstancedSha256 = Sha256Hex(drawPixels),
            computeToRenderSha256 = Sha256Hex(computedPixels),
            depthOrderReversedSha256 = Sha256Hex(reversedPixels),
            images = new
            {
                indexedInstanced = new { file = "indexed-instanced.png", sha256 = Sha256Hex(indexedInstancedPng) },
                computeToRender = new { file = "compute-to-render.png", sha256 = Sha256Hex(computeToRenderPng) },
                depthOrderReversed = new { file = "depth-order-reversed.png", sha256 = Sha256Hex(depthOrderReversedPng) }
            }
        }
    };
    var manifestJson = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
    var manifestPath = Path.Combine(proofArtifactsDirectory, "manifest.json");
    await File.WriteAllTextAsync(manifestPath, manifestJson + Environment.NewLine);
    Console.WriteLine($"LABORATORY_SCENE_MANIFEST={manifestPath}:SHA256={Sha256Hex(Encoding.UTF8.GetBytes(manifestJson))}");
}
Console.WriteLine("OFFSCREEN_IMAGE_DISPOSED=true");

await using var buffer = await device.CreateBufferAsync(new GpuBufferDescriptor(
    4096,
    GpuBufferUsage.TransferDestination | GpuBufferUsage.TransferSource,
    "Lavapipe transfer round-trip proof"));

var first = Enumerable.Range(0, 1024).Select(index => (byte)((index * 37 + 11) & 0xff)).ToArray();
var second = Enumerable.Range(0, 1536).Select(index => (byte)((index * 19 + 73) & 0xff)).ToArray();
var third = Enumerable.Range(0, 512).Select(index => (byte)((index * 13 + 191) & 0xff)).ToArray();
var replacement = Enumerable.Range(0, 1536).Select(index => (byte)((index * 29 + 101) & 0xff)).ToArray();

await device.UploadAsync(buffer, first, 0);
await device.UploadAsync(buffer, second, 1024);
await device.UploadAsync(buffer, third, 3072);

var firstReadback = await device.ReadbackAsync(buffer, (ulong)first.Length, 0);
var secondReadback = await device.ReadbackAsync(buffer, (ulong)second.Length, 1024);
var thirdReadback = await device.ReadbackAsync(buffer, (ulong)third.Length, 3072);

AssertEqual(first, firstReadback, "first upload/readback");
AssertEqual(second, secondReadback, "second upload/readback");
AssertEqual(third, thirdReadback, "third upload/readback");

// Rewrite an existing range to prove that a later submission supersedes earlier bytes.
await device.UploadAsync(buffer, replacement, 1024);
var replacementReadback = await device.ReadbackAsync(buffer, (ulong)replacement.Length, 1024);
AssertEqual(replacement, replacementReadback, "repeated upload to an existing range");

var full = await device.ReadbackAsync(buffer, 4096);
AssertEqual(first, full.AsSpan(0, first.Length).ToArray(), "full-buffer first range");
AssertEqual(replacement, full.AsSpan(1024, replacement.Length).ToArray(), "full-buffer overwritten range");
AssertEqual(third, full.AsSpan(3072, third.Length).ToArray(), "full-buffer third range");

await AssertThrowsAsync<ArgumentOutOfRangeException>(
    async () => await device.UploadAsync(buffer, new byte[16], 4090),
    "out-of-range upload");
await AssertThrowsAsync<ArgumentOutOfRangeException>(
    async () => await device.ReadbackAsync(buffer, 16, 4090),
    "out-of-range readback");

using (var cancelled = new CancellationTokenSource())
{
    cancelled.Cancel();
    await AssertThrowsAsync<OperationCanceledException>(
        async () => await device.UploadAsync(buffer, first, 0, cancelled.Token),
        "pre-submission upload cancellation");
    await AssertThrowsAsync<OperationCanceledException>(
        async () => await device.ReadbackAsync(buffer, 16, 0, cancelled.Token),
        "pre-submission readback cancellation");
}

await buffer.DisposeAsync();
if (!buffer.IsDisposed)
    throw new InvalidOperationException("Disposing the Vulkan buffer did not publish its disposed state.");
await AssertThrowsAsync<ObjectDisposedException>(
    async () => await device.ReadbackAsync(buffer, 16),
    "readback from a disposed buffer");

Console.WriteLine("PASS: software Vulkan device creation, native allocation, fenced transfers, compute-to-render, indexed instancing, depth occlusion, bounds, cancellation, and disposal.");
Console.WriteLine("EVIDENCE_CLASS=SOFTWARE_VULKAN_ONLY");
Console.WriteLine("NOT_PROVEN=physical GPU performance, physical measurements, AnyApp host presentation");

static void AssertEqual(byte[] expected, byte[] actual, string operation)
{
    if (!expected.AsSpan().SequenceEqual(actual))
        throw new InvalidOperationException($"Byte mismatch during {operation}.");
}

static async Task AssertThrowsAsync<TException>(Func<Task> operation, string description)
    where TException : Exception
{
    try
    {
        await operation();
    }
    catch (TException)
    {
        return;
    }

    throw new InvalidOperationException($"Expected {typeof(TException).Name} during {description}.");
}


static (
    string FixtureId,
    string FixtureVersion,
    string FacilityId,
    string FacilityVersion,
    string ExperimentId,
    string ExperimentVersion,
    string ModelId,
    string ModelVersion,
    string SpecimenSha256,
    string[] SemanticIds) LoadLaboratoryFixture()
{
    var path = Environment.GetEnvironmentVariable("LABORATORY_SPECIMEN_PATH")
        ?? throw new InvalidOperationException("LABORATORY_SPECIMEN_PATH must point to the checked-out Laboratories specimen manifest.");
    var specimenBytes = File.ReadAllBytes(path);
    using var document = JsonDocument.Parse(specimenBytes);
    var root = document.RootElement;
    RequireString(root, "fixtureId", "singularity-laboratories.electrical-thermal-teaching-specimen");
    RequireString(root, "fixtureVersion", "1.0.0");
    RequireString(root, "evidenceClass", "deterministic-educational-model-fixture");
    RequireString(root, "scientificStatus", "illustrative-model-output-not-physical-measurement");
    if (root.GetProperty("schemaVersion").GetInt32() != 1)
        throw new InvalidOperationException("The Laboratories specimen schema version is not supported.");

    var facility = root.GetProperty("facility");
    RequireString(facility, "id", "teaching-calorimetry-facility");
    RequireString(facility, "version", "1.0.0");
    var apparatus = facility.GetProperty("apparatus").EnumerateArray().Single();
    RequireString(apparatus, "id", "dc-resistive-heater");
    RequireString(apparatus, "apparatusType", "resistive-load-and-thermal-body");
    RequireString(apparatus, "roomId", "electrical-thermal-bench");

    var instruments = facility.GetProperty("instruments").EnumerateArray().ToArray();
    var electricalMeter = instruments.SingleOrDefault(item => item.GetProperty("id").GetString() == "electrical-meter");
    var thermalProbe = instruments.SingleOrDefault(item => item.GetProperty("id").GetString() == "thermal-state-probe");
    if (electricalMeter.ValueKind == JsonValueKind.Undefined || thermalProbe.ValueKind == JsonValueKind.Undefined)
        throw new InvalidOperationException("The Laboratories specimen is missing a required versioned instrument.");
    RequireString(electricalMeter, "instrumentVersion", "1.0.0");
    RequireString(electricalMeter, "calibrationReference", "illustrative-not-calibrated");
    RequireString(thermalProbe, "instrumentVersion", "1.0.0");
    RequireString(thermalProbe, "calibrationReference", "illustrative-not-calibrated");

    var channels = facility.GetProperty("measurementChannels").EnumerateArray().ToArray();
    var requiredChannels = new[]
    {
        (Id: "bus-voltage", Instrument: "electrical-meter", Quantity: "electric-potential", Unit: "V"),
        (Id: "load-current", Instrument: "electrical-meter", Quantity: "electric-current", Unit: "A"),
        (Id: "electrical-demand", Instrument: "electrical-meter", Quantity: "power", Unit: "W"),
        (Id: "thermal-temperature", Instrument: "thermal-state-probe", Quantity: "thermodynamic-temperature", Unit: "K"),
        (Id: "thermal-energy-transfer", Instrument: "thermal-state-probe", Quantity: "energy", Unit: "J")
    };
    foreach (var required in requiredChannels)
    {
        var channel = channels.SingleOrDefault(item => item.GetProperty("id").GetString() == required.Id);
        if (channel.ValueKind == JsonValueKind.Undefined)
            throw new InvalidOperationException($"The Laboratories specimen is missing measurement channel '{required.Id}'.");
        RequireString(channel, "instrumentId", required.Instrument);
        RequireString(channel, "quantity", required.Quantity);
        RequireString(channel, "unitSymbol", required.Unit);
    }

    var experiment = root.GetProperty("experiment");
    RequireString(experiment, "id", "electrical-thermal-coupling");
    RequireString(experiment, "version", "1.0.0");
    RequireString(experiment, "modelId", "TheSingularityWorkshop.Physics.Experiments.ElectricalThermalCouplingExperiment");
    RequireString(experiment, "modelVersion", "0.1.0-alpha.1");
    RequireString(experiment, "validationLevel", "EducationalModel");
    var expected = experiment.GetProperty("expectedObservation");
    if (expected.GetProperty("BusVoltageVolts").GetDouble() != 12d ||
        expected.GetProperty("DemandWatts").GetDouble() != 24d ||
        expected.GetProperty("TotalCurrentAmperes").GetDouble() != 2d ||
        expected.GetProperty("RemainingCapacityWatts").GetDouble() != 76d ||
        expected.GetProperty("IsOverloaded").GetBoolean() ||
        expected.GetProperty("ElectricalEnergyJoules").GetDouble() != 240d ||
        expected.GetProperty("ThermalEnergyTransferJoules").GetDouble() != 120d ||
        expected.GetProperty("EnergyNotTransferredToThermalBodyJoules").GetDouble() != 120d ||
        expected.GetProperty("FinalTemperatureKelvin").GetDouble() != 300.12d)
        throw new InvalidOperationException("The Laboratories specimen does not match the expected educational experiment observation.");

    var provenance = root.GetProperty("provenance");
    RequireString(provenance, "sourceRepository", "TrentBest/TheSingularityWorkshop.SingularityLaboratories");
    RequireString(provenance, "sourceBranch", "development");
    RequireString(provenance, "sourceModelAdapter", "src/Laboratory.PhysicsAdapter/ElectricalThermalCouplingModel.cs");
    RequireString(provenance, "sourceTest", "tests/SingularityLaboratories.Tests/ElectricalThermalCouplingModelTests.cs");

    var entities = root.GetProperty("sceneEntities").EnumerateArray().ToArray();
    string SemanticId(string role, string exactId, string source)
    {
        var match = entities.SingleOrDefault(item =>
            item.GetProperty("role").GetString() == role &&
            item.GetProperty("semanticId").GetString() == exactId);
        if (match.ValueKind == JsonValueKind.Undefined)
            throw new InvalidOperationException($"The Laboratories specimen is missing a semantic scene entity for role '{role}'.");
        RequireString(match, "semanticId", exactId);
        RequireString(match, "source", source);
        return exactId;
    }

    var semanticIds = new[]
    {
        SemanticId("resistive-load", "lab.electrical.resistive-load", "facility.apparatus/dc-resistive-heater"),
        SemanticId("lumped-thermal-body", "lab.thermal.lumped-body", "experiment.configuration.InitialMassKilograms+SpecificHeatCapacityJoulesPerKilogramKelvin"),
        SemanticId("instrument", "lab.instrument.electrical-meter", "facility.instruments/electrical-meter")
    };
    if (semanticIds.Distinct(StringComparer.Ordinal).Count() != semanticIds.Length)
        throw new InvalidOperationException("The Laboratories specimen semantic entity IDs must be unique.");

    return (
        root.GetProperty("fixtureId").GetString()!,
        root.GetProperty("fixtureVersion").GetString()!,
        facility.GetProperty("id").GetString()!,
        facility.GetProperty("version").GetString()!,
        experiment.GetProperty("id").GetString()!,
        experiment.GetProperty("version").GetString()!,
        experiment.GetProperty("modelId").GetString()!,
        experiment.GetProperty("modelVersion").GetString()!,
        Convert.ToHexString(SHA256.HashData(specimenBytes)).ToLowerInvariant(),
        semanticIds);
}

static byte[] NormalizeRgba8(byte[] pixels, Silk.NET.Vulkan.Format format)
{
    if (pixels.Length % 4 != 0)
        throw new ArgumentException("RGBA readback data must contain complete four-byte pixels.", nameof(pixels));

    var rgba = pixels.ToArray();
    if (format == Silk.NET.Vulkan.Format.B8G8R8A8Unorm)
    {
        for (var offset = 0; offset < rgba.Length; offset += 4)
            (rgba[offset], rgba[offset + 2]) = (rgba[offset + 2], rgba[offset]);
    }
    else if (format != Silk.NET.Vulkan.Format.R8G8B8A8Unorm)
    {
        throw new NotSupportedException($"PNG evidence does not support Vulkan readback format '{format}'.");
    }

    return rgba;
}

static byte[] EncodePngRgba8(byte[] rgba, int width, int height)
{
    if (width <= 0 || height <= 0)
        throw new ArgumentOutOfRangeException(nameof(width), "PNG dimensions must be positive.");
    if (rgba.Length != checked(width * height * 4))
        throw new ArgumentException("RGBA byte count does not match the requested PNG dimensions.", nameof(rgba));

    using var scanlines = new MemoryStream(checked((width * 4 + 1) * height));
    for (var row = 0; row < height; row++)
    {
        scanlines.WriteByte(0); // PNG filter type None.
        scanlines.Write(rgba, row * width * 4, width * 4);
    }

    using var compressed = new MemoryStream();
    using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        zlib.Write(scanlines.ToArray());

    using var png = new MemoryStream();
    png.Write([137, 80, 78, 71, 13, 10, 26, 10]);
    var header = new byte[13];
    BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, 4), (uint)width);
    BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4, 4), (uint)height);
    header[8] = 8; // Bit depth.
    header[9] = 6; // Truecolour with alpha (RGBA).
    WritePngChunk(png, "IHDR", header);
    WritePngChunk(png, "IDAT", compressed.ToArray());
    WritePngChunk(png, "IEND", []);
    return png.ToArray();
}

static void ValidatePngRgba8(byte[] png, byte[] expectedRgba, int width, int height)
{
    ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
    if (png.Length < signature.Length || !png.AsSpan(0, signature.Length).SequenceEqual(signature))
        throw new InvalidOperationException("PNG evidence has an invalid signature.");

    var offset = signature.Length;
    var hasHeader = false;
    var hasData = false;
    var hasEnd = false;
    using var compressed = new MemoryStream();
    while (offset < png.Length)
    {
        if (png.Length - offset < 12)
            throw new InvalidOperationException("PNG evidence ended inside a chunk header.");
        var dataLength = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset, 4));
        if (dataLength > int.MaxValue || dataLength > png.Length - offset - 12)
            throw new InvalidOperationException("PNG evidence contains an invalid chunk length.");

        var typeOffset = offset + 4;
        var dataOffset = offset + 8;
        var crcOffset = checked(dataOffset + (int)dataLength);
        var type = Encoding.ASCII.GetString(png, typeOffset, 4);
        var crcInput = new byte[4 + (int)dataLength];
        png.AsSpan(typeOffset, 4 + (int)dataLength).CopyTo(crcInput);
        var actualCrc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(crcOffset, 4));
        if (PngCrc32(crcInput) != actualCrc)
            throw new InvalidOperationException($"PNG evidence chunk '{type}' failed its CRC check.");

        switch (type)
        {
            case "IHDR":
                if (hasHeader || offset != signature.Length || dataLength != 13)
                    throw new InvalidOperationException("PNG evidence has an invalid IHDR chunk.");
                if (BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(dataOffset, 4)) != width ||
                    BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(dataOffset + 4, 4)) != height ||
                    png[dataOffset + 8] != 8 || png[dataOffset + 9] != 6 ||
                    png[dataOffset + 10] != 0 || png[dataOffset + 11] != 0 || png[dataOffset + 12] != 0)
                    throw new InvalidOperationException("PNG evidence dimensions or RGBA8 format do not match the source pixels.");
                hasHeader = true;
                break;
            case "IDAT":
                if (!hasHeader || hasEnd)
                    throw new InvalidOperationException("PNG evidence has an out-of-order IDAT chunk.");
                compressed.Write(png, dataOffset, (int)dataLength);
                hasData = true;
                break;
            case "IEND":
                if (!hasHeader || !hasData || dataLength != 0 || hasEnd)
                    throw new InvalidOperationException("PNG evidence has an invalid IEND chunk.");
                hasEnd = true;
                break;
        }

        offset = checked(crcOffset + 4);
        if (hasEnd)
            break;
    }

    if (!hasHeader || !hasData || !hasEnd || offset != png.Length)
        throw new InvalidOperationException("PNG evidence is missing a required chunk or contains trailing data.");

    using var decompressed = new MemoryStream();
    using (var zlib = new ZLibStream(new MemoryStream(compressed.ToArray()), CompressionMode.Decompress))
        zlib.CopyTo(decompressed);
    var scanlines = decompressed.ToArray();
    var expectedScanlineLength = checked((width * 4 + 1) * height);
    if (scanlines.Length != expectedScanlineLength)
        throw new InvalidOperationException("PNG evidence decompressed to an unexpected scanline length.");

    for (var row = 0; row < height; row++)
    {
        var rowOffset = row * (width * 4 + 1);
        if (scanlines[rowOffset] != 0 ||
            !scanlines.AsSpan(rowOffset + 1, width * 4).SequenceEqual(expectedRgba.AsSpan(row * width * 4, width * 4)))
            throw new InvalidOperationException($"PNG evidence round-trip mismatch on row {row}.");
    }
}

static void WritePngChunk(Stream output, string type, byte[] data)
{
    var typeBytes = Encoding.ASCII.GetBytes(type);
    if (typeBytes.Length != 4)
        throw new ArgumentException("PNG chunk types must contain exactly four ASCII characters.", nameof(type));

    Span<byte> length = stackalloc byte[4];
    BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
    output.Write(length);
    output.Write(typeBytes);
    output.Write(data);

    var crcInput = new byte[typeBytes.Length + data.Length];
    typeBytes.CopyTo(crcInput, 0);
    data.CopyTo(crcInput, typeBytes.Length);
    Span<byte> crc = stackalloc byte[4];
    BinaryPrimitives.WriteUInt32BigEndian(crc, PngCrc32(crcInput));
    output.Write(crc);
}

static uint PngCrc32(ReadOnlySpan<byte> bytes)
{
    var crc = 0xffffffffu;
    foreach (var value in bytes)
    {
        crc ^= value;
        for (var bit = 0; bit < 8; bit++)
            crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xedb88320u : crc >> 1;
    }
    return ~crc;
}

static void RequireString(JsonElement element, string property, string expected)
{
    if (element.GetProperty(property).GetString() != expected)
        throw new InvalidOperationException($"Laboratories specimen property '{property}' did not match the supported value '{expected}'.");
}

static string Sha256Hex(byte[] bytes) =>
    Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

static (VisualizerWorkloadBytes Workload, RendererHandoffEvidence Evidence) EncodeSceneWorkload(
    VisualizerGeometry geometry,
    VisualizerMaterial material,
    VisualizerInstanceBuffer instances,
    LaboratorySceneSourceSnapshot sourceSnapshot,
    IReadOnlyList<string> semanticIds,
    IReadOnlyList<int> firstInstances)
{
    if (semanticIds.Count != 3 || firstInstances.Count != semanticIds.Count)
        throw new ArgumentException("The Vulkan specimen proof requires three semantic scene entities and three instance ranges.");

    var declaredSemanticIds = sourceSnapshot.SemanticEntities.Select(entity => entity.SemanticId).ToHashSet(StringComparer.Ordinal);
    if (semanticIds.Any(id => !declaredSemanticIds.Contains(id)))
        throw new InvalidOperationException("A requested Renderer subject is not declared by the exact Laboratories source snapshot.");

    const ulong interactiveGeometryId = 11;
    const ulong nearGeometryId = 12;
    const ulong distantGeometryId = 13;
    const ulong materialId = 2;
    const ulong instanceResourceId = 3;
    var geometryByRepresentation = new Dictionary<RendererRepresentation, (ulong ResourceId, VisualizerGeometry Snapshot)>
    {
        [RendererRepresentation.Interactive] = (interactiveGeometryId, RepeatGeometry(geometry, 3, 11)),
        [RendererRepresentation.Near] = (nearGeometryId, RepeatGeometry(geometry, 2, 12)),
        [RendererRepresentation.Distant] = (distantGeometryId, RepeatGeometry(geometry, 1, 13))
    };
    var resources = new VisualizerResourceCatalog();
    foreach (var variant in geometryByRepresentation.Values)
        resources.SetGeometry(new VisualizerResourceId(variant.ResourceId), variant.Snapshot);
    resources.SetMaterial(new VisualizerResourceId(materialId), material);
    resources.SetInstances(new VisualizerResourceId(instanceResourceId), instances);

    var horizons = new[]
    {
        new EventHorizon("Interactive", 5, 60),
        new EventHorizon("Near", 20, 30),
        new EventHorizon("Distant", 100, 1)
    };
    var subjectPositions = new[] { new Vector3(2, 0, 0), new Vector3(10, 0, 0), new Vector3(30, 0, 0) };

    RenderFrame BuildRendererFrame(Vector3 observerPosition)
    {
        var view = new RenderView(observerPosition, Matrix4x4.Identity, Matrix4x4.Identity);
        var commands = new List<RenderDrawCommand>(semanticIds.Count);
        for (var index = 0; index < semanticIds.Count; index++)
        {
            var semanticId = semanticIds[index];
            var horizon = ObserverDistance.Select(Vector3.Distance(observerPosition, subjectPositions[index]), horizons);
            var representation = horizon.Name switch
            {
                "Interactive" => RendererRepresentation.Interactive,
                "Near" => RendererRepresentation.Near,
                "Distant" => RendererRepresentation.Distant,
                _ => throw new InvalidOperationException($"Unknown Renderer event horizon '{horizon.Name}'.")
            };

            var geometryVariant = geometryByRepresentation[representation];
            commands.Add(new RenderDrawCommand(
                new RenderResourceId(geometryVariant.ResourceId),
                new RenderResourceId(materialId),
                Matrix4x4.Identity,
                geometryVariant.Snapshot.Indices.Count,
                0,
                0,
                representation,
                new RenderResourceId(instanceResourceId),
                instanceCount: 1,
                firstInstance: firstInstances[index],
                entity: new RenderEntityId(StableEntityId(semanticId)),
                partId: new RenderEntityPartId(1)));
        }

        return new RenderFrame(
            view,
            commands,
            sourceSnapshot.SourceId,
            sourceSnapshot.SourceRevision,
            sourceSnapshot.SourceRevisionId);
    }

    var firstRendererFrame = BuildRendererFrame(Vector3.Zero);
    var movedRendererFrame = BuildRendererFrame(new Vector3(50, 0, 0));
    var adapter = new RendererFrameAdapter(
        new IdentityRendererResourceIdMapper(),
        new IdentityRendererImageIdMapper());
    var adapted = adapter.AdaptWithProvenance(firstRendererFrame);
    var movedAdapted = adapter.AdaptWithProvenance(movedRendererFrame);

    foreach (var candidate in new[] { adapted, movedAdapted })
    {
        if (candidate.SourceId != sourceSnapshot.SourceId ||
            candidate.SourceRevision != sourceSnapshot.SourceRevision ||
            candidate.SourceRevisionId != sourceSnapshot.SourceRevisionId)
            throw new InvalidOperationException("Renderer-to-Visualize adaptation did not preserve the exact Laboratories source revision.");
        if (candidate.Frame.Commands.Count != semanticIds.Count ||
            candidate.Frame.Commands.Any(command => !command.Entity.IsValid || !command.PartId.IsValid))
            throw new InvalidOperationException("Renderer-to-Visualize adaptation lost semantic entity or part identity.");
    }

    var firstRepresentations = firstRendererFrame.Commands.Select(command => command.Representation.ToString()).ToArray();
    var movedRepresentations = movedRendererFrame.Commands.Select(command => command.Representation.ToString()).ToArray();
    var selectionChanged = !firstRepresentations.SequenceEqual(movedRepresentations);
    if (!selectionChanged)
        throw new InvalidOperationException("Moving the observer did not change the real Renderer event-horizon selection.");

    var resolved = VisualizerFrameResolver.Resolve(adapted.Frame, resources);
    if (resolved.Count != semanticIds.Count ||
        resolved.Select(item => item.Command.Entity.Value).Distinct().Count() != semanticIds.Count)
        throw new InvalidOperationException("The Renderer-selected frame did not preserve all scientific semantic entity identities through Visualize resource resolution.");

    var semanticMappings = resolved.Select((item, index) => (object)new
    {
        semanticId = semanticIds[index],
        rendererEntityId = firstRendererFrame.Commands[index].Entity.Value,
        rendererPartId = firstRendererFrame.Commands[index].PartId.Value,
        visualizerEntityId = item.Command.Entity.Value,
        visualizerPartId = item.Command.PartId.Value,
        resolvedDrawIndex = index,
        resources = new
        {
            geometryResourceId = item.Command.Geometry.Value,
            materialResourceId = item.Command.Material.Value,
            instanceResourceId = item.Command.Instances.Value
        },
        drawCommand = new
        {
            indexCount = item.Command.IndexCount,
            firstIndex = item.Command.FirstIndex,
            vertexOffset = item.Command.BaseVertex,
            representation = item.Command.Representation.ToString(),
            instanceCount = item.Command.InstanceCount,
            sourceFirstInstance = item.Command.FirstInstance,
            compactedWorkloadInstanceIndex = index
        }
    }).ToArray();

    foreach (var item in resolved)
        Console.WriteLine($"RENDERER_SELECTED_SCIENTIFIC_ENTITY={item.Command.Entity.Value}:PART_{item.Command.PartId.Value}:REPRESENTATION_{item.Command.Representation}:RESOURCE_{item.Command.Geometry.Value}:RESOLVED");

    var evidence = new RendererHandoffEvidence(
        sourceSnapshot.SourceId,
        sourceSnapshot.SourceRevision,
        sourceSnapshot.SourceRevisionId,
        firstRendererFrame.View.ObserverPosition,
        firstRepresentations,
        firstRendererFrame.Commands.Sum(command => command.IndexCount),
        movedRendererFrame.View.ObserverPosition,
        movedRepresentations,
        movedRendererFrame.Commands.Sum(command => command.IndexCount),
        selectionChanged,
        semanticMappings);

    return (CombineWorkloads(resolved.Select(VisualizerWorkloadEncoder.Encode).ToArray()), evidence);
}


static VisualizerGeometry RepeatGeometry(VisualizerGeometry source, int repetitions, ulong revision)
{
    ArgumentNullException.ThrowIfNull(source);
    if (repetitions <= 0)
        throw new ArgumentOutOfRangeException(nameof(repetitions));

    var vertices = new List<VisualizerVertex>(checked(source.Vertices.Count * repetitions));
    var indices = new List<uint>(checked(source.Indices.Count * repetitions));
    for (var repeat = 0; repeat < repetitions; repeat++)
    {
        var vertexOffset = checked((uint)vertices.Count);
        vertices.AddRange(source.Vertices);
        foreach (var index in source.Indices)
            indices.Add(checked(index + vertexOffset));
    }

    return new VisualizerGeometry(revision, vertices, indices);
}

static ulong StableEntityId(string semanticId)
{
    const ulong offsetBasis = 14695981039346656037UL;
    const ulong prime = 1099511628211UL;
    var hash = offsetBasis;
    foreach (var value in Encoding.UTF8.GetBytes(semanticId))
    {
        hash ^= value;
        hash *= prime;
    }
    return hash == 0 ? 1UL : hash;
}

static VisualizerWorkloadBytes CombineWorkloads(IReadOnlyList<VisualizerWorkloadBytes> workloads)
{
    var vertices = new List<byte>();
    var indices = new List<byte>();
    var instances = new List<byte>();
    uint vertexOffset = 0;

    foreach (var workload in workloads)
    {
        vertices.AddRange(workload.Vertices);
        for (var offset = 0; offset < workload.Indices.Length; offset += sizeof(uint))
        {
            var index = BinaryPrimitives.ReadUInt32LittleEndian(workload.Indices.AsSpan(offset, sizeof(uint)));
            var encoded = new byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32LittleEndian(encoded, checked(index + vertexOffset));
            indices.AddRange(encoded);
        }
        instances.AddRange(workload.Instances);
        vertexOffset = checked(vertexOffset + (uint)workload.VertexCount);
    }

    return new VisualizerWorkloadBytes(vertices.ToArray(), indices.ToArray(), instances.ToArray());
}

sealed record RendererHandoffEvidence(
    string SourceId,
    long SourceRevision,
    string SourceRevisionId,
    Vector3 FirstObserverPosition,
    IReadOnlyList<string> FirstObserverRepresentations,
    int FirstObserverIndexWork,
    Vector3 MovedObserverPosition,
    IReadOnlyList<string> MovedObserverRepresentations,
    int MovedObserverIndexWork,
    bool ObserverMovementChangedSelection,
    IReadOnlyList<object> SemanticMappings);
