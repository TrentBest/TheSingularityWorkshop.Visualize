using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TheSingularityWorkshop.Visualize;

/// <summary>One explicitly supplied immutable scene frame and its source/timing provenance.</summary>
public sealed record VisualizerFrameSequenceInput
{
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

    public int FrameIndex { get; }
    public VisualizerFrame Frame { get; }
    public IVisualizerResourceProvider Resources { get; }
    public string SourceSceneId { get; }
    public string SourceSessionId { get; }
    public string SourceRevision { get; }
    public long PresentationTimestampTicks { get; }
    public long DurationTicks { get; }
    public string RendererRevision { get; }
}

/// <summary>One deterministic SVG frame artifact with its independently verifiable digest.</summary>
public sealed record VisualizerFrameSequenceFrame(
    int FrameIndex,
    long PresentationTimestampTicks,
    long DurationTicks,
    string MediaType,
    string Sha256,
    ReadOnlyMemory<byte> Content);

/// <summary>A finalized, deterministic SVG frame sequence. This is an animatic, not encoded video.</summary>
public sealed record VisualizerFrameSequenceArtifact(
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
    IReadOnlyList<VisualizerFrameSequenceFrame> Frames,
    string ManifestJson,
    string SequenceSha256);

/// <summary>Builds deterministic, provenance-bound SVG frame sequences from explicit frame inputs.</summary>
/// <remarks>This CPU/SVG artifact producer does not record a viewport, capture audio, or encode playable video.</remarks>
public static class VisualizerFrameSequenceExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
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

        var first = ordered[0];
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
            var svg = backend.BuildSvg(input.Frame, input.Resources, cancellationToken);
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
            Array.AsReadOnly(frames.ToArray()), manifestJson, sequenceDigest);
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
        string SequenceSha256 = "");

    private sealed record FrameManifest(
        int FrameIndex,
        long PresentationTimestampTicks,
        long DurationTicks,
        string MediaType,
        int ByteLength,
        string Sha256);
}
