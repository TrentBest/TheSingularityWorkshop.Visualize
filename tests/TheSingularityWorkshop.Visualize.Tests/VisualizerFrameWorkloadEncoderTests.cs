using System.Buffers.Binary;
using System.Numerics;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizerFrameWorkloadEncoderTests
{
    [Fact]
    public void Encode_PacksUniqueResourcesOnceAndPreservesOrderedDrawRanges()
    {
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(10), Geometry(revision: 4, vertexCount: 4,
            indices: [0, 1, 2, 2, 1, 3]));
        catalog.SetGeometry(new VisualizerResourceId(11), Geometry(revision: 7, vertexCount: 3,
            indices: [0, 1, 2]));
        catalog.SetMaterial(new VisualizerResourceId(20), new VisualizerMaterial(2, new Vector4(0.2f, 0.4f, 0.6f, 1)));
        catalog.SetInstances(new VisualizerResourceId(30), new VisualizerInstanceBuffer(9,
        [
            new VisualizerInstance(Matrix4x4.Identity, Vector4.One),
            new VisualizerInstance(Matrix4x4.CreateTranslation(1, 0, 0), Vector4.One),
            new VisualizerInstance(Matrix4x4.CreateTranslation(2, 0, 0), Vector4.One)
        ]));

        var frame = new VisualizerFrame(View(),
        [
            Draw(10, 1, 101, firstIndex: 3, baseVertex: 0, instances: 30, instanceCount: 2, firstInstance: 1),
            Draw(10, 2, 102, firstIndex: 0, baseVertex: 1, instances: 30, instanceCount: 1, firstInstance: 0),
            Draw(11, 3, 103, firstIndex: 0, baseVertex: 0, transform: Matrix4x4.CreateTranslation(5, 0, 0))
        ]);

        var plan = VisualizerFrameResourcePlanner.Plan(frame, catalog);
        var workload = VisualizerFrameWorkloadEncoder.Encode(plan);

        Assert.Equal(7, workload.VertexCount); // shared geometry 10 is packed only once
        Assert.Equal(9, workload.IndexCount);
        Assert.Equal(4, workload.InstanceCount); // shared source instances plus one private draw record
        Assert.Equal(frame.View, workload.View);
        Assert.Equal(new[] { 0, 1, 2 }, workload.Draws.Select(draw => draw.CommandIndex));
        Assert.Equal(new ulong[] { 1, 2, 3 }, workload.Draws.Select(draw => draw.Entity.Value));
        Assert.Equal(new ulong[] { 101, 102, 103 }, workload.Draws.Select(draw => draw.PartId.Value));

        Assert.Equal(3, workload.Draws[0].FirstIndex);
        Assert.Equal(0, workload.Draws[0].VertexOffset);
        Assert.Equal(1, workload.Draws[0].FirstInstance);
        Assert.Equal(2, workload.Draws[0].InstanceCount);
        Assert.Equal((ulong)4, workload.Draws[0].GeometryRevision);
        Assert.Equal((ulong)9, workload.Draws[0].InstanceRevision);

        Assert.Equal(0, workload.Draws[1].FirstIndex);
        Assert.Equal(1, workload.Draws[1].VertexOffset);
        Assert.Equal(0, workload.Draws[1].FirstInstance);
        Assert.Equal(1, workload.Draws[1].InstanceCount);

        Assert.Equal(6, workload.Draws[2].FirstIndex);
        Assert.Equal(4, workload.Draws[2].VertexOffset);
        Assert.Equal(3, workload.Draws[2].FirstInstance);
        Assert.Null(workload.Draws[2].InstanceRevision);
        Assert.False(workload.Draws[2].Instances.IsValid);

        // The non-instanced draw's transform is retained in its private 80-byte record.
        var translationX = BitConverter.Int32BitsToSingle(
            BinaryPrimitives.ReadInt32LittleEndian(workload.Instances.AsSpan(3 * 80 + 48, 4)));
        Assert.Equal(5f, translationX);
    }

    [Fact]
    public void Encode_IsDeterministicForTheSameCoherentPlan()
    {
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(10), Geometry(1, 3, [0, 1, 2]));
        catalog.SetMaterial(new VisualizerResourceId(20), new VisualizerMaterial(1, Vector4.One));
        var frame = new VisualizerFrame(View(), [Draw(10, 1, 101)]);

        var plan = VisualizerFrameResourcePlanner.Plan(frame, catalog);
        var first = VisualizerFrameWorkloadEncoder.Encode(plan);
        var second = VisualizerFrameWorkloadEncoder.Encode(plan);

        Assert.Equal(first.Vertices, second.Vertices);
        Assert.Equal(first.Indices, second.Indices);
        Assert.Equal(first.Instances, second.Instances);
        Assert.Equal(first.Draws, second.Draws);
    }

    private static VisualizerGeometry Geometry(ulong revision, int vertexCount, uint[] indices)
    {
        var vertices = Enumerable.Range(0, vertexCount)
            .Select(index => new VisualizerVertex(
                new Vector3(index, index + 1, index + 2), Vector3.UnitZ, Vector2.Zero, Vector4.One))
            .ToArray();
        return new VisualizerGeometry(revision, vertices, indices);
    }

    private static VisualizerView View() => new(
        new Vector3(2, 3, 4),
        Matrix4x4.CreateTranslation(-2, -3, -4),
        Matrix4x4.CreateScale(0.75f, 0.8f, 1f));

    private static VisualizerDrawCommand Draw(
        ulong geometry,
        ulong entity,
        ulong part,
        int firstIndex = 0,
        int baseVertex = 0,
        Matrix4x4? transform = null,
        ulong instances = 0,
        int instanceCount = 1,
        int firstInstance = 0) =>
        new(
            new VisualizerResourceId(geometry),
            new VisualizerResourceId(20),
            transform ?? Matrix4x4.Identity,
            3,
            firstIndex,
            baseVertex,
            VisualizerRepresentation.Near,
            instances == 0 ? default : new VisualizerResourceId(instances),
            instanceCount,
            firstInstance,
            new VisualizerEntityId(entity),
            new VisualizerEntityPartId(part));
}
