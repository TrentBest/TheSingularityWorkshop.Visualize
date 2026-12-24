using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheSingularityWorkshop.Visualize;

/// <summary>One explicitly supplied immutable scene frame and its source/timing provenance.</summary>
public sealed record VisualizerFrameSequenceInput
{
    /// <summary>Creates a frame input pinned to one source session and renderer revision.</summary>
    public VisualizerFrameSequenceInput(
        int frameIndex,
        VisualizerFrame frame,
        IVisualizerResourceProvider resources,
        string sourceSceneId,
        string sourceSessionId,
        string sourceRevision,
        long presentationTimestampTicks,
        long durationTicks,
        string rendererRevision)
    {
        if (frameIndex < 0) throw new ArgumentOutOfRangeException(nameof(frameIndex));
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceSceneId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceSessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRevision);
        ArgumentException.ThrowIfNullOrWhiteSpace(rendererRevision);
        if (presentationTimestampTicks < 0) throw new ArgumentOutOfRangeException(nameof(presentationTimestampTicks));
        if (durationTicks <= 0) throw new ArgumentOutOfRangeException(nameof(durationTicks));

        FrameIndex = frameIndex;
        Frame = frame;
        Resources = resources;
        SourceSceneId = sourceSceneId;
        SourceSessionId = sourceSessionId;
        SourceRevision = sourceRevision;
        PresentationTimestampTicks = presentationTimestampTicks;
        DurationTicks = durationTicks;
        RendererRevision = rendererRevision;
    }

    /// <summary>Gets the zero-based position in the sequence.</summary>
    public int FrameIndex { get; }
    /// <summary>Gets the immutable Visualizer frame snapshot.</summary>
    public VisualizerFrame Frame { get; }
    /// <summary>Gets the host-owned logical resource provider used to resolve this frame.</summary>
    public IVisualizerResourceProvider Resources { get; }
    /// <summary>Gets the source scene identity.</summary>
    public string SourceSceneId { get; }
    /// <summary>Gets the source session identity.</summary>
    public string SourceSessionId { get; }
    /// <summary>Gets the exact source revision token.</summary>
    public string SourceRevision { get; }
    /// <summary>Gets the intended presentation timestamp in .NET ticks.</summary>
    public long PresentationTimestampTicks { get; }
    /// <summary>Gets the intended frame duration in .NET ticks.</summary>
    public long DurationTicks { get; }
    /// <summary>Gets the exact Renderer/adapter revision token.</summary>
    public string RendererRevision { get; }
}

/// <summary>One deterministic SVG frame artifact with its independently verifiable digest.</summary>
public sealed record VisualizerFrameSequenceFrame
{
    /// <summary>Initializes a frame artifact.</summary>
    public VisualizerFrameSequenceFrame(int frameIndex, long presentationTimestampTicks, long durationTicks,
        string mediaType, string sha256, ReadOnlyMemory<byte> content)
    {
        FrameIndex = frameIndex;
        PresentationTimestampTicks = presentationTimestampTicks;
        DurationTicks = durationTicks;
        MediaType = mediaType;
        Sha256 = sha256;
        Content = content;
    }

    /// <summary>Gets the zero-based sequence position.</summary>
    public int FrameIndex { get; }
    /// <summary>Gets the intended presentation timestamp in .NET ticks.</summary>
    public long PresentationTimestampTicks { get; }
    /// <summary>Gets the intended frame duration in .NET ticks.</summary>
    public long DurationTicks { get; }
    /// <summary>Gets the SVG media type.</summary>
    public string MediaType { get; }
    /// <summary>Gets the lowercase hexadecimal SHA-256 digest of the exact frame bytes.</summary>
    public string Sha256 { get; }
    /// <summary>Gets read-only access to the exact UTF-8 SVG frame bytes.</summary>
    public ReadOnlyMemory<byte> Content { get; }
}

/// <summary>A finalized, deterministic SVG frame sequence. This is an animatic, not encoded video.</summary>
public sealed record VisualizerFrameSequenceArtifact
{
    private readonly byte[] _unsignedManifestBytes;
    /// <summary>Initializes a finalized frame-sequence artifact.</summary>
    public VisualizerFrameSequenceArtifact(string sequenceId, string representation, int width, int height,
        string sourceSceneId, string sourceSessionId, string sourceRevision, string rendererRevision,
        string backendName, string backendApi, IReadOnlyList<VisualizerFrameSequenceFrame> frames,
        string manifestJson, byte[] unsignedManifestBytes, string sequenceSha256)
    {
        SequenceId = sequenceId;
        Representation = representation;
        Width = width;
        Height = height;
        SourceSceneId = sourceSceneId;
        SourceSessionId = sourceSessionId;
        SourceRevision = sourceRevision;
        RendererRevision = rendererRevision;
        BackendName = backendName;
        BackendApi = backendApi;
        Frames = frames;
        ManifestJson = manifestJson;
        _unsignedManifestBytes = (byte[])unsignedManifestBytes.Clone();
        SequenceSha256 = sequenceSha256;
    }

    /// <summary>Gets the stable sequence identity.</summary>
    public string SequenceId { get; }
    /// <summary>Gets the explicit frame-sequence/animatic representation label.</summary>
    public string Representation { get; }
    /// <summary>Gets the rendered frame width in pixels.</summary>
    public int Width { get; }
    /// <summary>Gets the rendered frame height in pixels.</summary>
    public int Height { get; }
    /// <summary>Gets the source scene identity.</summary>
    public string SourceSceneId { get; }
    /// <summary>Gets the source session identity.</summary>
    public string SourceSessionId { get; }
    /// <summary>Gets the exact source revision token.</summary>
    public string SourceRevision { get; }
    /// <summary>Gets the exact renderer revision token.</summary>
    public string RendererRevision { get; }
    /// <summary>Gets the backend implementation name reported by Visualize.</summary>
    public string BackendName { get; }
    /// <summary>Gets the backend API/execution mechanism reported by Visualize.</summary>
    public string BackendApi { get; }
    /// <summary>Gets the ordered frame artifacts.</summary>
    public IReadOnlyList<VisualizerFrameSequenceFrame> Frames { get; }
    /// <summary>Gets the stable versioned JSON manifest.</summary>
    public string ManifestJson { get; }
    /// <summary>Gets a defensive copy of the exact unsigned manifest bytes used as the sequence-digest prefix.</summary>
    public byte[] UnsignedManifestBytes => (byte[])_unsignedManifestBytes.Clone();
    /// <summary>Gets the lowercase hexadecimal sequence SHA-256 digest.</summary>
    public string SequenceSha256 { get; }
}

/// <summary>Builds deterministic, provenance-bound SVG frame sequences from explicit frame inputs.</summary>
/// <remarks>This CPU/SVG artifact producer does not record a viewport, capture audio, or encode playable video.</remarks>
public static class VisualizerFrameSequenceExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Renders and finalizes an ordered sequence; no artifact is returned after partial failure.</summary>
    public static VisualizerFrameSequenceArtifact Export(
        string sequenceId,
        IEnumerable<VisualizerFrameSequenceInput> inputs,
        int width = 800,
        int height = 600,
        string background = "#ffffff",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sequenceId);
        ArgumentNullException.ThrowIfNull(inputs);
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        var ordered = inputs.ToArray();
        if (ordered.Length == 0) throw new ArgumentException("At least one frame is required.", nameof(inputs));

        var first = ordered[0] ?? throw new ArgumentException("Frame input 0 is null.", nameof(inputs));
        for (var i = 0; i < ordered.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var input = ordered[i] ?? throw new ArgumentException($"Frame input {i} is null.", nameof(inputs));
            if (input.FrameIndex != i)
                throw new ArgumentException($"Frame indices must be contiguous and ordered; expected {i}, received {input.FrameIndex}.", nameof(inputs));
            if (input.SourceSceneId != first.SourceSceneId ||
                input.SourceSessionId != first.SourceSessionId ||
                input.SourceRevision != first.SourceRevision ||
                input.RendererRevision != first.RendererRevision)
                throw new ArgumentException($"Frame {i} has source or renderer provenance drift.", nameof(inputs));
            if (i > 0 && input.PresentationTimestampTicks < checked(
                    ordered[i - 1].PresentationTimestampTicks + ordered[i - 1].DurationTicks))
                throw new ArgumentException($"Frame {i} overlaps or precedes the preceding presentation interval.", nameof(inputs));
        }

        var backend = new SvgVisualizerBackend(_ => { }, width, height, background);
        var frames = new List<VisualizerFrameSequenceFrame>(ordered.Length);
        foreach (var input in ordered)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var snapshot = SnapshotResources(input.Frame, input.Resources);
            var svg = backend.BuildSvg(input.Frame, snapshot, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var bytes = Encoding.UTF8.GetBytes(svg);
            frames.Add(new VisualizerFrameSequenceFrame(
                input.FrameIndex,
                input.PresentationTimestampTicks,
                input.DurationTicks,
                "image/svg+xml",
                Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
                bytes));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var capabilities = backend.Capabilities;
        var frameManifest = frames.Select(frame => new FrameManifest(
            frame.FrameIndex, frame.PresentationTimestampTicks, frame.DurationTicks,
            frame.MediaType, frame.Content.Length, frame.Sha256)).ToArray();
        var unsignedManifest = new Manifest(
            "visualize.frame-sequence.v1", sequenceId, "frame-sequence/animatic-not-video",
            width, height, first.SourceSceneId, first.SourceSessionId, first.SourceRevision,
            first.RendererRevision, capabilities.BackendName, capabilities.ApiName, frameManifest);
        var unsignedBytes = JsonSerializer.SerializeToUtf8Bytes(unsignedManifest, JsonOptions);
        var sequenceDigest = ComputeSequenceDigest(unsignedBytes, frames, cancellationToken);
        var signedManifest = unsignedManifest with { SequenceSha256 = sequenceDigest };
        var manifestJson = JsonSerializer.Serialize(signedManifest, JsonOptions);

        return new VisualizerFrameSequenceArtifact(
            sequenceId, "frame-sequence/animatic-not-video", width, height,
            first.SourceSceneId, first.SourceSessionId, first.SourceRevision,
            first.RendererRevision, capabilities.BackendName, capabilities.ApiName,
            Array.AsReadOnly(frames.ToArray()), manifestJson, unsignedBytes, sequenceDigest);
    }

    private static VisualizerResourceCatalog SnapshotResources(
        VisualizerFrame frame,
        IVisualizerResourceProvider resources)
    {
        var snapshot = new VisualizerResourceCatalog();
        var geometryRevisions = new Dictionary<VisualizerResourceId, ulong>();
        var materialRevisions = new Dictionary<VisualizerResourceId, ulong>();
        var instanceRevisions = new Dictionary<VisualizerResourceId, ulong>();

        foreach (var command in frame.Commands)
        {
            if (!resources.TryGetGeometry(command.Geometry, out var geometry) || geometry is null)
                throw new InvalidOperationException($"Missing geometry resource {command.Geometry.Value} while snapshotting frame.");
            if (!resources.TryGetMaterial(command.Material, out var material) || material is null)
                throw new InvalidOperationException($"Missing material resource {command.Material.Value} while snapshotting frame.");

            if (geometryRevisions.TryGetValue(command.Geometry, out var geometryRevision))
            {
                if (geometryRevision != geometry.Revision)
                    throw new InvalidOperationException($"Geometry resource {command.Geometry.Value} changed revision while the frame was being snapshotted.");
            }
            else
            {
                geometryRevisions.Add(command.Geometry, geometry.Revision);
                snapshot.SetGeometry(command.Geometry, geometry);
            }

            if (materialRevisions.TryGetValue(command.Material, out var materialRevision))
            {
                if (materialRevision != material.Revision)
                    throw new InvalidOperationException($"Material resource {command.Material.Value} changed revision while the frame was being snapshotted.");
            }
            else
            {
                materialRevisions.Add(command.Material, material.Revision);
                snapshot.SetMaterial(command.Material, material);
            }

            if (command.Instances.IsValid)
            {
                if (!resources.TryGetInstances(command.Instances, out var instances) || instances is null)
                    throw new InvalidOperationException($"Missing instance resource {command.Instances.Value} while snapshotting frame.");
                if (instanceRevisions.TryGetValue(command.Instances, out var instanceRevision))
                {
                    if (instanceRevision != instances.Revision)
                        throw new InvalidOperationException($"Instance resource {command.Instances.Value} changed revision while the frame was being snapshotted.");
                }
                else
                {
                    instanceRevisions.Add(command.Instances, instances.Revision);
                    snapshot.SetInstances(command.Instances, instances);
                }
            }
        }

        return snapshot;
    }

    private static string ComputeSequenceDigest(
        byte[] manifestBytes,
        IReadOnlyList<VisualizerFrameSequenceFrame> frames,
        CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(manifestBytes);
        Span<byte> length = stackalloc byte[sizeof(int)];
        foreach (var frame in frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            BinaryPrimitives.WriteInt32LittleEndian(length, frame.Content.Length);
            hash.AppendData(length);
            hash.AppendData(frame.Content.Span);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private sealed record Manifest(
        string Schema,
        string SequenceId,
        string Representation,
        int Width,
        int Height,
        string SourceSceneId,
        string SourceSessionId,
        string SourceRevision,
        string RendererRevision,
        string BackendName,
        string BackendApi,
        IReadOnlyList<FrameManifest> Frames,
        string? SequenceSha256 = null);

    private sealed record FrameManifest(
        int FrameIndex,
        long PresentationTimestampTicks,
        long DurationTicks,
        string MediaType,
        int ByteLength,
        string Sha256);
}
