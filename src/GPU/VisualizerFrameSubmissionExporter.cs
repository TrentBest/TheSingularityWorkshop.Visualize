using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheSingularityWorkshop.Visualize.GPU;

/// <summary>Backend-neutral source provenance attached to a serialized Visualizer frame.</summary>
/// <remarks>Renderer adapters should copy their sidecar identity/revision here without changing frame semantics.</remarks>
public sealed record VisualizerFrameProvenance
{
    /// <summary>Creates provenance for one immutable source snapshot.</summary>
    public VisualizerFrameProvenance(string? sourceId, long sourceRevision, string? sourceRevisionId = null)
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
        SourceRevisionId = sourceRevisionId;
    }

    /// <summary>Gets the authoritative source identifier, or null when the frame is unprovenanced.</summary>
    public string? SourceId { get; }

    /// <summary>Gets the exact source revision.</summary>
    public long SourceRevision { get; }

    /// <summary>Gets the opaque source-owned revision token, when available.</summary>
    public string? SourceRevisionId { get; }
}

/// <summary>Semantic identity for one slot in a VisualizerInstanceBuffer.</summary>
public sealed record VisualizerInstanceIdentity(ulong EntityId, ulong PartId, VisualizerRepresentation Representation);

/// <summary>Exports a validated frame and its logical resource snapshots as versioned browser transport JSON.</summary>
/// <remarks>
/// Schema v1 deliberately carries logical IDs and CPU snapshots, never GPU handles. Matrices are
/// emitted as System.Numerics row-major M11..M44 float arrays. A WebGPU consumer may upload those
/// 16 floats directly as a WGSL column-major mat4x4 when using column-vector multiplication; that
/// interpretation is the transpose required to preserve System.Numerics row-vector transform semantics.
/// Vertex layout v1 is position XYZ float32; index layout is uint32; instance layout v1 is a
/// row-major 4x4 transform followed by linear RGBA float32.
/// </remarks>
public static class VisualizerFrameSubmissionExporter
{
    /// <summary>Stable version identifier for the browser submission envelope.</summary>
    public const string Schema = "visualize.browser-submission.v1";
    /// <summary>Versioned envelope with per-instance semantic identity sidecars.</summary>
    public const string SchemaV2 = "visualize.browser-submission.v2";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    /// <summary>Validates and serializes one frame, its referenced resources, and its source provenance.</summary>
    public static string Export(
        VisualizerFrame frame,
        IVisualizerResourceProvider resources,
        VisualizerFrameProvenance provenance)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(provenance);

        return ExportCore(frame, resources, provenance, Schema, suppliedIdentities: null);
    }

    /// <summary>Exports a v2 envelope with per-instance semantic identity metadata.</summary>
    public static string ExportV2(
        VisualizerFrame frame,
        IVisualizerResourceProvider resources,
        VisualizerFrameProvenance provenance,
        IReadOnlyDictionary<ulong, IReadOnlyList<VisualizerInstanceIdentity>> instanceIdentities)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(provenance);
        ArgumentNullException.ThrowIfNull(instanceIdentities);
        return ExportCore(frame, resources, provenance, SchemaV2, instanceIdentities);
    }

    private static string ExportCore(VisualizerFrame frame, IVisualizerResourceProvider resources, VisualizerFrameProvenance provenance, string schema, IReadOnlyDictionary<ulong, IReadOnlyList<VisualizerInstanceIdentity>>? suppliedIdentities)
    {
        var resolved = Resolve(frame, resources);
        var identitiesByResource = suppliedIdentities is null ? null : BuildInstanceIdentities(resolved, suppliedIdentities);
        var geometries = new List<GeometryResource>();
        var materials = new List<MaterialResource>();
        var instances = new List<object>();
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
                instances.Add(suppliedIdentities is null
                    ? ToInstancesV1(command.Instances.Value, draw.Instances)
                    : ToInstancesV2(command.Instances.Value, draw.Instances, identitiesByResource![command.Instances.Value]));
        }

        var envelope = new SubmissionEnvelope(
            schema,
            new SourceProvenance(provenance.SourceId, provenance.SourceRevision, provenance.SourceRevisionId),
            new FrameView(
                Vector(frame.View.ObserverPosition),
                Matrix(frame.View.View),
                Matrix(frame.View.Projection)),
            suppliedIdentities is not null ? frame.Commands.Select(ToV2Command).ToArray() : frame.Commands.Select(ToCommand).ToArray(),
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

        return JsonSerializer.Serialize(envelope, JsonOptions);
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
        command.Representation,
        command.Instances.IsValid ? command.Instances.Value : null,
        command.InstanceCount,
        command.FirstInstance,
        command.Entity.Value,
        command.PartId.Value);

    private static V2DrawCommand ToV2Command(VisualizerDrawCommand command)
    {
        var instanced = command.Instances.IsValid;
        return new V2DrawCommand(command.Geometry.Value, command.Material.Value, Matrix(command.WorldTransform),
            command.IndexCount, command.FirstIndex, command.BaseVertex, command.Representation,
            instanced ? command.Instances.Value : null, command.InstanceCount, command.FirstInstance,
            instanced ? "per-instance" : "draw", instanced ? null : command.Entity.Value, instanced ? null : command.PartId.Value);
    }

    private static Dictionary<ulong, InstanceIdentity[]> BuildInstanceIdentities(
        IReadOnlyList<ResolvedVisualizerDrawCommand> resolved,
        IReadOnlyDictionary<ulong, IReadOnlyList<VisualizerInstanceIdentity>> supplied)
    {
        var required = resolved.Where(draw => draw.Instances is not null && draw.Command.Instances.IsValid)
            .Select(draw => draw.Command.Instances.Value).Distinct().ToHashSet();
        if (!required.SetEquals(supplied.Keys))
            throw new InvalidOperationException("The v2 identity sidecar must contain exactly the instance resources referenced by the frame.");

        var result = new Dictionary<ulong, InstanceIdentity[]>();
        foreach (var resourceId in required)
        {
            var values = supplied[resourceId];
            var resource = resolved.First(draw => draw.Command.Instances.IsValid && draw.Command.Instances.Value == resourceId).Instances!;
            if (values.Count != resource.Instances.Count)
                throw new InvalidOperationException($"Instance resource {resourceId} identity count {values.Count} does not match instance count {resource.Instances.Count}.");
            var identities = values.Select(value => new InstanceIdentity(value.EntityId, value.PartId, value.Representation)).ToArray();
            if (identities.Select(value => (value.EntityId, value.PartId)).Distinct().Count() != identities.Length)
                throw new InvalidOperationException($"Instance resource {resourceId} contains duplicate entity/part identities.");
            result.Add(resourceId, identities);
        }

        foreach (var draw in resolved)
        {
            var command = draw.Command;
            if (!command.Instances.IsValid) continue;
            var identities = result[command.Instances.Value];
            for (var offset = 0; offset < command.InstanceCount; offset++)
            {
                var index = checked(command.FirstInstance + offset);
                if (identities[index].Representation != command.Representation)
                    throw new InvalidOperationException($"Instance resource {command.Instances.Value} slot {index} representation does not match its draw command.");
            }
        }
        return result;
    }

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

    private static InstanceResourceV1 ToInstancesV1(ulong id, VisualizerInstanceBuffer instances) =>
        new(id, instances.Revision, "matrix4x4.row-major.float32+rgba.float32", instances.Instances.Select(instance =>
            new Instance(Matrix(instance.WorldTransform), Vector(instance.Color))).ToArray());

    private static InstanceResourceV2 ToInstancesV2(ulong id, VisualizerInstanceBuffer instances, InstanceIdentity[] identities) =>
        new(id, instances.Revision, "matrix4x4.row-major.float32+rgba.float32", instances.Instances.Select(instance =>
            new Instance(Matrix(instance.WorldTransform), Vector(instance.Color))).ToArray(), identities);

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
        FrameView View,
        object[] Commands,
        List<GeometryResource> Geometries,
        List<MaterialResource> Materials,
        List<InstanceResource> Instances,
        ImageComposition[] ImageCompositions);

    private sealed record SourceProvenance(string? SourceId, long SourceRevision, string? SourceRevisionId);
    private sealed record FrameView(float[] ObserverPosition, float[] ViewMatrix, float[] ProjectionMatrix);
    private sealed record DrawCommand(ulong GeometryId, ulong MaterialId, float[] WorldTransform, int IndexCount, int FirstIndex, int BaseVertex, VisualizerRepresentation Representation, ulong? InstanceResourceId, int InstanceCount, int FirstInstance, ulong EntityId, ulong PartId);
    private sealed record V2DrawCommand(ulong GeometryId, ulong MaterialId, float[] WorldTransform, int IndexCount, int FirstIndex, int BaseVertex, VisualizerRepresentation Representation, ulong? InstanceResourceId, int InstanceCount, int FirstInstance, string IdentityMode, ulong? EntityId, ulong? PartId);
    private sealed record GeometryResource(ulong Id, ulong Revision, string VertexLayout, float[] Positions, string IndexFormat, uint[] Indices);
    private sealed record MaterialResource(ulong Id, ulong Revision, float[] BaseColorLinear, bool IsDoubleSided);
    private sealed record InstanceResourceV1(ulong Id, ulong Revision, string InstanceLayout, Instance[] Values);
    private sealed record InstanceResourceV2(ulong Id, ulong Revision, string InstanceLayout, Instance[] Values, InstanceIdentity[] Identities);
    private sealed record Instance(float[] WorldTransform, float[] ColorLinear);
    private sealed record InstanceIdentity(ulong EntityId, ulong PartId, VisualizerRepresentation Representation);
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
