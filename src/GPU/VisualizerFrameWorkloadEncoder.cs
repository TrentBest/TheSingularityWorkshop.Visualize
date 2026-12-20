using System.Buffers;
using System.Buffers.Binary;
using System.Numerics;
using TheSingularityWorkshop.Visualize;

namespace TheSingularityWorkshop.Visualize.GPU;

/// <summary>A contiguous frame workload plus the ordered indexed-draw ranges that consume it.</summary>
/// <remarks>
/// Geometry and instance snapshots are packed once per logical resource. Each draw retains its
/// own index range, vertex offset, instance range, semantic identity, and resource revisions.
/// The workload is CPU data only; a backend remains responsible for upload and submission.
/// </remarks>
public sealed class VisualizerFrameWorkload
{
    internal VisualizerFrameWorkload(
        VisualizerView view,
        byte[] vertices,
        byte[] indices,
        byte[] instances,
        IReadOnlyList<VisualizerFrameDrawRange> draws)
    {
        View = view;
        Vertices = vertices;
        Indices = indices;
        Instances = instances;
        Draws = draws;
    }

    /// <summary>Gets the observer view carried by the source frame.</summary>
    public VisualizerView View { get; }

    /// <summary>Gets packed position-only XYZ float32 vertices.</summary>
    public byte[] Vertices { get; }

    /// <summary>Gets packed uint32 indices.</summary>
    public byte[] Indices { get; }

    /// <summary>Gets packed 80-byte transform-and-color instance records.</summary>
    public byte[] Instances { get; }

    /// <summary>Gets ordered draw ranges; one entry exists for each original frame command.</summary>
    public IReadOnlyList<VisualizerFrameDrawRange> Draws { get; }

    /// <summary>Gets the number of packed vertices.</summary>
    public int VertexCount => Vertices.Length / VisualizerWorkloadEncoder.VertexStrideBytes;

    /// <summary>Gets the number of packed indices.</summary>
    public int IndexCount => Indices.Length / VisualizerWorkloadEncoder.IndexStrideBytes;

    /// <summary>Gets the number of packed instances.</summary>
    public int InstanceCount => Instances.Length / VisualizerWorkloadEncoder.InstanceStrideBytes;
}

/// <summary>
/// One original draw mapped into the frame's shared packed buffers.
/// Offsets are expressed in Vulkan-compatible index, vertex, and instance units.
/// </summary>
public sealed record VisualizerFrameDrawRange(
    int CommandIndex,
    VisualizerEntityId Entity,
    VisualizerEntityPartId PartId,
    VisualizerResourceId Geometry,
    ulong GeometryRevision,
    VisualizerResourceId Material,
    ulong MaterialRevision,
    VisualizerResourceId Instances,
    ulong? InstanceRevision,
    int FirstIndex,
    int IndexCount,
    int VertexOffset,
    int FirstInstance,
    int InstanceCount,
    VisualizerRepresentation Representation);

/// <summary>Encodes a coherent resource plan into shared contiguous arrays and ordered draw ranges.</summary>
public static class VisualizerFrameWorkloadEncoder
{
    /// <summary>
    /// Packs each unique geometry and instance resource once, then maps every original draw to its
    /// ranges. Non-instanced commands receive a private one-record instance range containing their
    /// command transform and material base color.
    /// </summary>
    public static VisualizerFrameWorkload Encode(VisualizerFrameResourcePlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var vertices = new ArrayBufferWriter<byte>();
        var indices = new ArrayBufferWriter<byte>();
        var instances = new ArrayBufferWriter<byte>();
        var geometryVertexOffsets = new int[plan.Geometries.Count];
        var geometryIndexOffsets = new int[plan.Geometries.Count];
        var instanceOffsets = new int[plan.Instances.Count];

        for (var resourceIndex = 0; resourceIndex < plan.Geometries.Count; resourceIndex++)
        {
            var resource = plan.Geometries[resourceIndex];
            geometryVertexOffsets[resourceIndex] = vertices.WrittenCount / VisualizerWorkloadEncoder.VertexStrideBytes;
            geometryIndexOffsets[resourceIndex] = indices.WrittenCount / VisualizerWorkloadEncoder.IndexStrideBytes;

            foreach (var vertex in resource.Snapshot.Vertices)
                WriteVector3(vertices, vertex.Position);
            foreach (var index in resource.Snapshot.Indices)
                WriteUInt32(indices, index);
        }

        for (var resourceIndex = 0; resourceIndex < plan.Instances.Count; resourceIndex++)
        {
            var resource = plan.Instances[resourceIndex];
            instanceOffsets[resourceIndex] = instances.WrittenCount / VisualizerWorkloadEncoder.InstanceStrideBytes;
            foreach (var instance in resource.Snapshot.Instances)
                WriteInstance(instances, instance.WorldTransform, instance.Color);
        }

        var draws = new VisualizerFrameDrawRange[plan.Draws.Count];
        foreach (var planned in plan.Draws)
        {
            var resolved = planned.Resolved;
            var command = resolved.Command;
            var geometry = plan.Geometries[planned.GeometryResourceIndex];
            var material = plan.Materials[planned.MaterialResourceIndex];

            var firstIndex = checked(geometryIndexOffsets[planned.GeometryResourceIndex] + command.FirstIndex);
            var vertexOffset = checked(geometryVertexOffsets[planned.GeometryResourceIndex] + command.BaseVertex);
            int firstInstance;
            ulong? instanceRevision;
            VisualizerResourceId instanceId;

            if (planned.InstanceResourceIndex is int instanceResourceIndex)
            {
                var instanceResource = plan.Instances[instanceResourceIndex];
                firstInstance = checked(instanceOffsets[instanceResourceIndex] + command.FirstInstance);
                instanceRevision = instanceResource.Revision;
                instanceId = instanceResource.Id;
            }
            else
            {
                firstInstance = instances.WrittenCount / VisualizerWorkloadEncoder.InstanceStrideBytes;
                WriteInstance(instances, command.WorldTransform, material.Snapshot.BaseColor);
                instanceRevision = null;
                instanceId = default;
            }

            draws[planned.CommandIndex] = new VisualizerFrameDrawRange(
                planned.CommandIndex,
                command.Entity,
                command.PartId,
                geometry.Id,
                geometry.Revision,
                material.Id,
                material.Revision,
                instanceId,
                instanceRevision,
                firstIndex,
                command.IndexCount,
                vertexOffset,
                firstInstance,
                command.InstanceCount,
                command.Representation);
        }

        return new VisualizerFrameWorkload(
            plan.View,
            vertices.WrittenSpan.ToArray(),
            indices.WrittenSpan.ToArray(),
            instances.WrittenSpan.ToArray(),
            Array.AsReadOnly(draws));
    }

    private static void WriteVector3(ArrayBufferWriter<byte> writer, Vector3 value)
    {
        WriteSingle(writer, value.X);
        WriteSingle(writer, value.Y);
        WriteSingle(writer, value.Z);
    }

    private static void WriteUInt32(ArrayBufferWriter<byte> writer, uint value)
    {
        var destination = writer.GetSpan(sizeof(uint));
        BinaryPrimitives.WriteUInt32LittleEndian(destination, value);
        writer.Advance(sizeof(uint));
    }

    private static void WriteInstance(ArrayBufferWriter<byte> writer, Matrix4x4 matrix, Vector4 color)
    {
        WriteSingle(writer, matrix.M11); WriteSingle(writer, matrix.M12); WriteSingle(writer, matrix.M13); WriteSingle(writer, matrix.M14);
        WriteSingle(writer, matrix.M21); WriteSingle(writer, matrix.M22); WriteSingle(writer, matrix.M23); WriteSingle(writer, matrix.M24);
        WriteSingle(writer, matrix.M31); WriteSingle(writer, matrix.M32); WriteSingle(writer, matrix.M33); WriteSingle(writer, matrix.M34);
        WriteSingle(writer, matrix.M41); WriteSingle(writer, matrix.M42); WriteSingle(writer, matrix.M43); WriteSingle(writer, matrix.M44);
        WriteSingle(writer, color.X); WriteSingle(writer, color.Y); WriteSingle(writer, color.Z); WriteSingle(writer, color.W);
    }

    private static void WriteSingle(ArrayBufferWriter<byte> writer, float value)
    {
        if (!float.IsFinite(value))
            throw new InvalidOperationException("Cannot encode a non-finite value in the frame workload.");
        var destination = writer.GetSpan(sizeof(float));
        BinaryPrimitives.WriteInt32LittleEndian(destination, BitConverter.SingleToInt32Bits(value));
        writer.Advance(sizeof(float));
    }
}
