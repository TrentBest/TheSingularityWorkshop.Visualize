using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheSingularityWorkshop.Visualize.GPU;


/// <summary>Backend-neutral source provenance attached to a serialized Visualizer frame.</summary>
/// <remarks>Renderer adapters should copy their sidecar identity/revision here without changing frame semantics.</remarks>
public sealed record VisualizerFrameProvenance
{
    /// <summary>Creates provenance for one immutable source snapshot.</summary>
    public VisualizerFrameProvenance(string? sourceId, long sourceRevision, string? sourceRevisionId = null,
        string? observerId = null, long observerRevision = 0,
        string? coordinateFrame = null, string? spatialUnit = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sourceRevision);
        if (sourceId is null && sourceRevision != 0)
            throw new ArgumentException("A source revision requires a source identifier.", nameof(sourceRevision));
        if (sourceId is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        if (sourceRevisionId is not null && string.IsNullOrWhiteSpace(sourceRevisionId))
            throw new ArgumentException("A source revision identifier cannot be empty or whitespace.", nameof(sourceRevisionId));
        if (sourceId is null && sourceRevisionId is not null)
            throw new ArgumentException("A source revision identifier requires a source identifier.", nameof(sourceRevisionId));

        SourceId = sourceId;
        SourceRevision = sourceRevision;
        ArgumentOutOfRangeException.ThrowIfNegative(observerRevision);
        if (observerId is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(observerId);
        if (observerId is null && observerRevision != 0)
            throw new ArgumentException("An observer revision requires an observer identifier.", nameof(observerRevision));
        if (observerId is not null && sourceId is null)
            throw new ArgumentException("Observer provenance requires source provenance.", nameof(observerId));

        if ((coordinateFrame is null) != (spatialUnit is null))
            throw new ArgumentException("Coordinate-frame and spatial-unit provenance must be supplied together.", nameof(coordinateFrame));
        if (coordinateFrame is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(coordinateFrame);
            ArgumentException.ThrowIfNullOrWhiteSpace(spatialUnit);
            if (sourceId is null)
                throw new ArgumentException("Spatial provenance requires source provenance.", nameof(coordinateFrame));
        }

        SourceRevisionId = sourceRevisionId;
        ObserverId = observerId;
        ObserverRevision = observerRevision;
        CoordinateFrame = coordinateFrame;
        SpatialUnit = spatialUnit;
    }

    /// <summary>Gets the observer identity supplied by the authoritative host, when present.</summary>
    public string? ObserverId { get; }

    /// <summary>Gets the observer/view revision supplied by the authoritative host.</summary>
    public long ObserverRevision { get; }

    /// <summary>Gets the authoritative source identifier, or null when the frame is unprovenanced.</summary>
    public string? SourceId { get; }

    /// <summary>Gets the exact source revision.</summary>
    public long SourceRevision { get; }

    /// <summary>Gets the opaque source-owned revision token, when available.</summary>
    public string? SourceRevisionId { get; }

    /// <summary>Gets the source coordinate-frame identity, when supplied.</summary>
    public string? CoordinateFrame { get; }

    /// <summary>Gets the source spatial unit, when supplied.</summary>
    public string? SpatialUnit { get; }
}

/// <summary>Exports a validated frame and its logical resource snapshots as versioned browser transport JSON.</summary>
/// <remarks>
/// Schema v1 deliberately carries logical IDs and CPU snapshots, never GPU handles. Matrices are
/// emitted as System.Numerics row-major M11..M44 float arrays. A WebGPU consumer may upload those
/// 16 floats directly as a WGSL column-major mat4x4 when using column-vector multiplication; that
/// interpretation is the transpose required to preserve System.Numerics row-vector transform semantics.
/// Vertex layout v1 is position XYZ float32; index layout is uint32; instance layout v1 is a
/// row-major 4x4 transform followed by linear RGBA float32.
/// </remarks>
public static partial class VisualizerFrameSubmissionExporter
{
    /// <summary>Stable version identifier for the browser submission envelope.</summary>
    public const string Schema = "visualize.browser-submission.v1";

    /// <summary>Validates and serializes one frame, its referenced resources, and its source provenance.</summary>
    public static string Export(
        VisualizerFrame frame,
        IVisualizerResourceProvider resources,
        VisualizerFrameProvenance provenance)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(provenance);

        var resolved = Resolve(frame, resources);
        var geometries = new List<GeometryResource>();
        var materials = new List<MaterialResource>();
        var instances = new List<InstanceResource>();
        var geometryIds = new HashSet<ulong>();
        var materialIds = new HashSet<ulong>();
        var instanceIds = new HashSet<ulong>();

        foreach (var draw in resolved)
        {
            var command = draw.Command;
            if (geometryIds.Add(command.Geometry.Value))
                geometries.Add(ToGeometry(command.Geometry.Value, draw.Geometry));
            if (materialIds.Add(command.Material.Value))
                materials.Add(ToMaterial(command.Material.Value, draw.Material));
            if (draw.Instances is not null && instanceIds.Add(command.Instances.Value))
            {
                var identityMap = BuildIdentityMap(command.Instances.Value, draw.Instances.Instances.Count, frame.Commands);
                instances.Add(ToInstances(command.Instances.Value, draw.Instances, identityMap));
            }
        }

        var envelope = new SubmissionEnvelope(
            Schema,
            new SourceProvenance(provenance.SourceId, provenance.SourceRevision, provenance.SourceRevisionId,
                provenance.CoordinateFrame, provenance.SpatialUnit),
            provenance.ObserverId is null ? null : new ObserverProvenance(provenance.ObserverId, provenance.ObserverRevision),
            new FrameView(
                Vector(frame.View.ObserverPosition),
                Matrix(frame.View.View),
                Matrix(frame.View.Projection)),
            frame.Commands.Select(ToCommand).ToArray(),
            geometries,
            materials,
            instances,
            frame.ImageCompositions.Select(image => new ImageComposition(
                image.Image.Value,
                image.SourceBucket,
                image.ContentRevision,
                image.SourceRevision,
                image.ObserverRevision,
                image.PixelWidth,
                image.PixelHeight,
                image.Layer)).ToArray());

        return JsonSerializer.Serialize(envelope, SubmissionJsonContext.Default.SubmissionEnvelope);
    }

    private static IReadOnlyList<ResolvedVisualizerDrawCommand> Resolve(
        VisualizerFrame frame,
        IVisualizerResourceProvider resources) =>
        VisualizerFrameResolver.Resolve(frame, resources);

    private static DrawCommand ToCommand(VisualizerDrawCommand command) => new(
        command.Geometry.Value,
        command.Material.Value,
        Matrix(command.WorldTransform),
        command.IndexCount,
        command.FirstIndex,
        command.BaseVertex,
        RepresentationName(command.Representation),
        command.Instances.IsValid ? command.Instances.Value : null,
        command.InstanceCount,
        command.FirstInstance,
        SemanticIdentity(command.Entity.Value),
        SemanticIdentity(command.PartId.Value),
        command.SemanticRole);

    private static GeometryResource ToGeometry(ulong id, VisualizerGeometry geometry)
    {
        var positions = new float[checked(geometry.Vertices.Count * 3)];
        for (var i = 0; i < geometry.Vertices.Count; i++)
        {
            var position = geometry.Vertices[i].Position;
            positions[i * 3] = position.X;
            positions[i * 3 + 1] = position.Y;
            positions[i * 3 + 2] = position.Z;
        }

        return new GeometryResource(id, geometry.Revision, "position.xyz.float32", positions, "uint32", geometry.Indices.ToArray());
    }

    private static MaterialResource ToMaterial(ulong id, VisualizerMaterial material) =>
        new(id, material.Revision, Vector(material.BaseColor), material.IsDoubleSided);

    private static InstanceIdentity[]? BuildIdentityMap(
        ulong resourceId,
        int instanceCount,
        IReadOnlyList<VisualizerDrawCommand> commands)
    {
        var identities = new InstanceIdentity?[instanceCount];
        foreach (var command in commands)
        {
            if (!command.Instances.IsValid || command.Instances.Value != resourceId)
                continue;

            // A grouped draw's command identity does not identify each member instance.
            // Likewise, overlapping ranges are ambiguous and must not be guessed.
            if (command.InstanceCount != 1 || command.FirstInstance < 0 || command.FirstInstance >= instanceCount)
                return null;
            if (identities[command.FirstInstance] is not null)
                return null;

            identities[command.FirstInstance] = new InstanceIdentity(
                SemanticIdentity(command.Entity.Value),
                SemanticIdentity(command.PartId.Value),
                RepresentationName(command.Representation),
                command.SemanticRole);
        }

        if (identities.Any(identity => identity is null))
            return null;

        return identities.Select(identity => identity!).ToArray();
    }

    private static InstanceResource ToInstances(
        ulong id,
        VisualizerInstanceBuffer instances,
        InstanceIdentity[]? identityMap) =>
        new(id, instances.Revision, "matrix4x4.row-major.float32+rgba.float32", instances.Instances.Select(instance =>
            new Instance(Matrix(instance.WorldTransform), Vector(instance.Color))).ToArray(), identityMap);

    private static string RepresentationName(VisualizerRepresentation value) => value.ToString().ToLowerInvariant();

    private static object SemanticIdentity(ulong value) => value <= 9_007_199_254_740_991UL ? value : value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static float[] Vector(Vector3 value) => [value.X, value.Y, value.Z];
    private static float[] Vector(Vector4 value) => [value.X, value.Y, value.Z, value.W];

    private static float[] Matrix(Matrix4x4 value) =>
    [
        value.M11, value.M12, value.M13, value.M14,
        value.M21, value.M22, value.M23, value.M24,
        value.M31, value.M32, value.M33, value.M34,
        value.M41, value.M42, value.M43, value.M44
    ];

    private sealed record SubmissionEnvelope(
        string Schema,
        SourceProvenance Source,
        ObserverProvenance? Observer,
        FrameView View,
        DrawCommand[] Commands,
        List<GeometryResource> Geometries,
        List<MaterialResource> Materials,
        List<InstanceResource> Instances,
        ImageComposition[] ImageCompositions);

    private sealed record SourceProvenance(
        string? SourceId, long SourceRevision, string? SourceRevisionId,
        string? CoordinateFrame, string? SpatialUnit);
    private sealed record ObserverProvenance(string ObserverId, long ObserverRevision);
    private sealed record FrameView(float[] ObserverPosition, float[] ViewMatrix, float[] ProjectionMatrix);
    private sealed record DrawCommand(
        ulong GeometryId,
        ulong MaterialId,
        float[] WorldTransform,
        int IndexCount,
        int FirstIndex,
        int BaseVertex,
        string Representation,
        ulong? InstanceResourceId,
        int InstanceCount,
        int FirstInstance,
        object EntityId,
        object PartId,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SemanticRole);
    private sealed record GeometryResource(ulong Id, ulong Revision, string VertexLayout, float[] Positions, string IndexFormat, uint[] Indices);
    private sealed record MaterialResource(ulong Id, ulong Revision, float[] BaseColorLinear, bool IsDoubleSided);
    private sealed record InstanceResource(
        ulong Id,
        ulong Revision,
        string InstanceLayout,
        Instance[] Values,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] InstanceIdentity[]? IdentityMap = null);
    private sealed record InstanceIdentity(
        object EntityId,
        object PartId,
        VisualizerRepresentation Representation,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SemanticRole);
    private sealed record Instance(float[] WorldTransform, float[] ColorLinear);

    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        GenerationMode = JsonSourceGenerationMode.Default)]
    [JsonSerializable(typeof(SubmissionEnvelope))]
    private sealed partial class SubmissionJsonContext : JsonSerializerContext;

    private sealed record ImageComposition(
        ulong ImageId,
        ulong SourceBucket,
        ulong ContentRevision,
        ulong SourceRevision,
        ulong ObserverRevision,
        int PixelWidth,
        int PixelHeight,
        int Layer);
}
