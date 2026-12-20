using System.Numerics;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

/// <summary>
/// Synthetic, deterministic Academy-shaped consumer data. This proves the existing
/// Renderer-to-Visualize CPU realization path; it is not a live Experiences snapshot
/// or a Vulkan pixel/readback proof.
/// </summary>
public sealed class AcademyScenePipelineTests
{
    [Fact]
    public void AcademyScene_PreservesProvenanceIdentityAndOrderThroughResolutionAndEncoding()
    {
        var source = CreateAcademyFrame();
        var adapted = new RendererFrameAdapter().AdaptWithProvenance(source);
        var catalog = CreateResources();

        Assert.True(adapted.HasSourceProvenance);
        Assert.Equal("academy-fixture", adapted.SourceId);
        Assert.Equal(17, adapted.SourceRevision);
        Assert.Equal("academy-observer", adapted.ObserverId);
        Assert.Equal(4, adapted.ObserverRevision);
        Assert.Equal("world-right-handed-y-up", adapted.CoordinateFrame);
        Assert.Equal("meters", adapted.SpatialUnit);

        var resolved = VisualizerFrameResolver.Resolve(adapted.Frame, catalog);

        Assert.Equal(14, resolved.Count);
        Assert.Equal(Enumerable.Range(1, 14).Select(value => (ulong)value),
            resolved.Select(draw => draw.Command.Entity.Value));
        Assert.Equal(Enumerable.Range(101, 14).Select(value => (ulong)value),
            resolved.Select(draw => draw.Command.PartId.Value));

        var encoded = resolved.Select(VisualizerWorkloadEncoder.Encode).ToArray();
        Assert.Equal(14, encoded.Length);
        Assert.All(encoded, bytes =>
        {
            Assert.Equal(3, bytes.VertexCount);
            Assert.Equal(3, bytes.IndexCount);
            Assert.Equal(1, bytes.InstanceCount);
            Assert.Equal(36, bytes.Vertices.Length);
            Assert.Equal(12, bytes.Indices.Length);
            Assert.Equal(80, bytes.Instances.Length);
        });

        // Stable fixture output: repeating resolution/encoding produces identical byte streams.
        var repeated = VisualizerFrameResolver.Resolve(adapted.Frame, catalog)
            .Select(VisualizerWorkloadEncoder.Encode)
            .ToArray();
        for (var i = 0; i < encoded.Length; i++)
        {
            Assert.Equal(encoded[i].Vertices, repeated[i].Vertices);
            Assert.Equal(encoded[i].Indices, repeated[i].Indices);
            Assert.Equal(encoded[i].Instances, repeated[i].Instances);
        }
    }


    [Fact]
    public void AcademyScene_FramePlanDeduplicatesSharedResourcesAndPreservesOrderedDrawIdentity()
    {
        var adapted = new RendererFrameAdapter().AdaptWithProvenance(CreateAcademyFrame());
        var plan = VisualizerFrameResourcePlanner.Plan(adapted.Frame, CreateResources());

        Assert.Single(plan.Geometries);
        Assert.Single(plan.Materials);
        Assert.Empty(plan.Instances);
        Assert.Equal(14, plan.Draws.Count);
        Assert.Equal(Enumerable.Range(0, 14), plan.Draws.Select(draw => draw.CommandIndex));
        Assert.All(plan.Draws, draw =>
        {
            Assert.Equal(0, draw.GeometryResourceIndex);
            Assert.Equal(0, draw.MaterialResourceIndex);
            Assert.Null(draw.InstanceResourceIndex);
        });
        Assert.Equal(Enumerable.Range(1, 14).Select(value => (ulong)value),
            plan.Draws.Select(draw => draw.Resolved.Command.Entity.Value));
        Assert.Equal(Enumerable.Range(101, 14).Select(value => (ulong)value),
            plan.Draws.Select(draw => draw.Resolved.Command.PartId.Value));
        Assert.All(plan.Geometries, resource => Assert.Equal((ulong)1, resource.Revision));
        Assert.All(plan.Materials, resource => Assert.Equal((ulong)1, resource.Revision));
    }

    [Fact]
    public void AcademyScene_RejectsMissingGeometryBeforeEncoding()
    {
        var source = CreateAcademyFrame(geometry: 999);
        var adapted = new RendererFrameAdapter().AdaptWithProvenance(source);
        var error = Assert.Throws<InvalidOperationException>(
            () => VisualizerFrameResolver.Resolve(adapted.Frame, CreateResources()));

        Assert.Contains("Draw command 0", error.Message);
        Assert.Contains("geometry", error.Message);
        Assert.Contains("999", error.Message);
    }

    private static RenderFrame CreateAcademyFrame(ulong geometry = 10)
    {
        var commands = new List<RenderDrawCommand>
        {
            Draw(geometry, 1, 101, Matrix4x4.CreateScale(12, 0.1f, 12)), // casting plane
        };

        // Five rune anchors around the casting plane.
        for (var i = 0; i < 5; i++)
        {
            var angle = i * (MathF.Tau / 5f);
            commands.Add(Draw(geometry, (ulong)(2 + i), (ulong)(102 + i),
                Matrix4x4.CreateScale(0.35f) *
                Matrix4x4.CreateTranslation(MathF.Cos(angle) * 2.5f, 0.2f, MathF.Sin(angle) * 2.5f)));
        }

        // Five connecting thread segments, two hand guides, and the central sphere.
        for (var i = 0; i < 5; i++)
        {
            var angle = i * (MathF.Tau / 5f);
            commands.Add(Draw(geometry, (ulong)(7 + i), (ulong)(107 + i),
                Matrix4x4.CreateScale(2.2f, 0.035f, 0.035f) *
                Matrix4x4.CreateRotationY(angle) *
                Matrix4x4.CreateTranslation(0, 0.45f, 0)));
        }

        commands.Add(Draw(geometry, 12, 112,
            Matrix4x4.CreateScale(0.18f) * Matrix4x4.CreateTranslation(-0.7f, 1.1f, 0)));
        commands.Add(Draw(geometry, 13, 113,
            Matrix4x4.CreateScale(0.18f) * Matrix4x4.CreateTranslation(0.7f, 1.1f, 0)));
        commands.Add(Draw(geometry, 14, 114,
            Matrix4x4.CreateScale(0.55f) * Matrix4x4.CreateTranslation(0, 1.5f, 0)));

        return new RenderFrame(
            new RenderView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
            commands,
            "academy-fixture",
            17,
            Array.Empty<RenderImageComposition>(),
            "academy-observer",
            4,
            "world-right-handed-y-up",
            "meters",
            "academy-fixture:revision-17");
    }

    private static RenderDrawCommand Draw(
        ulong geometry,
        ulong entity,
        ulong part,
        Matrix4x4 transform) =>
        new(
            new RenderResourceId(geometry),
            new RenderResourceId(20),
            transform,
            3,
            0,
            0,
            RendererRepresentation.Near,
            entity: new RenderEntityId(entity),
            partId: new RenderEntityPartId(part));

    private static VisualizerResourceCatalog CreateResources()
    {
        var catalog = new VisualizerResourceCatalog();
        catalog.SetGeometry(new VisualizerResourceId(10), new VisualizerGeometry(1,
        [
            new VisualizerVertex(Vector3.Zero, Vector3.UnitY, Vector2.Zero, Vector4.One),
            new VisualizerVertex(Vector3.UnitX, Vector3.UnitY, Vector2.UnitX, Vector4.One),
            new VisualizerVertex(Vector3.UnitZ, Vector3.UnitY, Vector2.UnitY, Vector4.One)
        ], [0, 1, 2]));
        catalog.SetMaterial(new VisualizerResourceId(20), new VisualizerMaterial(1, new Vector4(0.35f, 0.65f, 0.9f, 1)));
        return catalog;
    }
}
