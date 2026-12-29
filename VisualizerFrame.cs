using System.Numerics;

namespace TheSingularityWorkshop.Visualize;

/// <summary>Represents one observer-relative presentation snapshot supplied to Visualizer.</summary>
/// <remarks>A thin adapter maps the Workshop Renderer frame to this backend-neutral contract.</remarks>
public sealed class VisualizerFrame
{
    /// <summary>Creates a frame snapshot from a view, ordered draws, and ordered retained-image compositions.</summary>
    public VisualizerFrame(
        VisualizerView view,
        IEnumerable<VisualizerDrawCommand> commands,
        IEnumerable<VisualizerImageComposition>? imageCompositions = null)
    {
        ArgumentNullException.ThrowIfNull(commands);
        if (!float.IsFinite(view.ObserverPosition.X) ||
            !float.IsFinite(view.ObserverPosition.Y) ||
            !float.IsFinite(view.ObserverPosition.Z))
            throw new ArgumentOutOfRangeException(nameof(view), "Observer position components must be finite.");

        if (!VisualizerMatrixValidation.IsFinite(view.View))
            throw new ArgumentOutOfRangeException(nameof(view), "View matrix components must be finite.");
        if (!VisualizerMatrixValidation.IsFinite(view.Projection))
            throw new ArgumentOutOfRangeException(nameof(view), "Projection matrix components must be finite.");

        var compositions = imageCompositions?.ToArray() ?? [];
        if (compositions.Any(composition => !composition.Image.IsValid))
            throw new ArgumentException("Every image composition must reference a valid retained image.", nameof(imageCompositions));
        for (var index = 1; index < compositions.Length; index++)
        {
            if (compositions[index].Layer < compositions[index - 1].Layer)
                throw new ArgumentException(
                    "Image compositions must be supplied in back-to-front layer order.",
                    nameof(imageCompositions));
        }

        View = view;
        Commands = Array.AsReadOnly(commands.ToArray());
        ImageCompositions = Array.AsReadOnly(compositions);
    }

    /// <summary>Gets the view state for this frame.</summary>
    public VisualizerView View { get; }

    /// <summary>Gets the immutable ordered draw-command snapshot.</summary>
    public IReadOnlyList<VisualizerDrawCommand> Commands { get; }

    /// <summary>Gets retained-image composition operations in back-to-front order.</summary>
    public IReadOnlyList<VisualizerImageComposition> ImageCompositions { get; }
}

/// <summary>Describes observer/view transforms for a presentation frame.</summary>
public readonly record struct VisualizerView(Vector3 ObserverPosition, Matrix4x4 View, Matrix4x4 Projection);

/// <summary>Identifies the representation chosen upstream by Renderer.</summary>
public enum VisualizerRepresentation
{
    /// <summary>Only semantic existence is required.</summary>
    Semantic = 0,
    /// <summary>An aggregate environmental representation is sufficient.</summary>
    Aggregate = 1,
    /// <summary>A distant visual representation is sufficient.</summary>
    Distant = 2,
    /// <summary>A near-field representation is required.</summary>
    Near = 3,
    /// <summary>Interactive detail is required.</summary>
    Interactive = 4
}

/// <summary>Stable semantic identity carried across Renderer-to-Visualize adaptation.</summary>
/// <remarks>This is presentation identity, not a geometry or material resource ID. Aggregates should use aggregate identity.</remarks>
public readonly record struct VisualizerEntityId(ulong Value)
{
    /// <summary>Gets whether this ID identifies an entity.</summary>
    public bool IsValid => Value != 0;

    /// <summary>Gets the unassigned identity.</summary>
    public static VisualizerEntityId Invalid => default;
}

/// <summary>Stable identity for one draw part within a semantic entity; zero means unassigned.</summary>
public readonly record struct VisualizerEntityPartId(ulong Value)
{
    /// <summary>Gets whether this part identity is assigned.</summary>
    public bool IsValid => Value != 0;
    /// <summary>Gets the unassigned identity.</summary>
    public static VisualizerEntityPartId Invalid => default;
}

/// <summary>Describes one backend-neutral indexed draw operation, optionally using an instance-data range.</summary>
public readonly record struct VisualizerDrawCommand
{
    /// <summary>Initializes an indexed draw command.</summary>
    public VisualizerDrawCommand(
        VisualizerResourceId geometry,
        VisualizerResourceId material,
        Matrix4x4 worldTransform,
        int indexCount,
        int firstIndex,
        int baseVertex,
        VisualizerRepresentation representation,
        VisualizerResourceId instances = default,
        int instanceCount = 1,
        int firstInstance = 0,
        VisualizerEntityId entity = default,
        VisualizerEntityPartId partId = default,
        string? semanticRole = null)
    {
        if (!geometry.IsValid)
            throw new ArgumentException("A valid geometry resource is required.", nameof(geometry));
        if (!material.IsValid)
            throw new ArgumentException("A valid material resource is required.", nameof(material));
        if (!VisualizerMatrixValidation.IsFinite(worldTransform))
            throw new ArgumentOutOfRangeException(nameof(worldTransform), "World transform components must be finite.");
        if (indexCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(indexCount));
        if (firstIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(firstIndex));
        if (!Enum.IsDefined(representation))
            throw new ArgumentOutOfRangeException(nameof(representation), representation, "The representation value is not defined.");
        if (instanceCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(instanceCount));
        if (firstInstance < 0)
            throw new ArgumentOutOfRangeException(nameof(firstInstance));
        if (!instances.IsValid && (instanceCount != 1 || firstInstance != 0))
            throw new ArgumentException("An instance-data resource is required for an instanced range.", nameof(instances));
        if (semanticRole is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(semanticRole);

        Geometry = geometry;
        Material = material;
        WorldTransform = worldTransform;
        IndexCount = indexCount;
        FirstIndex = firstIndex;
        BaseVertex = baseVertex;
        Representation = representation;
        Entity = entity;
        PartId = partId;
        SemanticRole = semanticRole;
        Instances = instances;
        InstanceCount = instanceCount;
        FirstInstance = firstInstance;
    }

    /// <summary>Gets the geometry resource identifier.</summary>
    public VisualizerResourceId Geometry { get; }
    /// <summary>Gets the material resource identifier.</summary>
    public VisualizerResourceId Material { get; }
    /// <summary>Gets the world transform for a non-instanced draw.</summary>
    public Matrix4x4 WorldTransform { get; }
    /// <summary>Gets the number of indices to draw per instance.</summary>
    public int IndexCount { get; }
    /// <summary>Gets the first index in the geometry resource.</summary>
    public int FirstIndex { get; }
    /// <summary>Gets the base vertex offset.</summary>
    public int BaseVertex { get; }
    /// <summary>Gets the representation selected by the upstream Renderer.</summary>
    public VisualizerRepresentation Representation { get; }
    /// <summary>Gets the stable semantic entity identity; invalid means identity was not assigned.</summary>
    public VisualizerEntityId Entity { get; }
    /// <summary>Gets the optional stable draw-part identity within the semantic entity.</summary>
    public VisualizerEntityPartId PartId { get; }
    /// <summary>Gets the optional source-defined semantic role; null preserves legacy producer behavior.</summary>
    public string? SemanticRole { get; }
    /// <summary>Gets the optional instance-data resource identifier; invalid means one non-instanced draw.</summary>
    public VisualizerResourceId Instances { get; }
    /// <summary>Gets the number of instances to draw.</summary>
    public int InstanceCount { get; }
    /// <summary>Gets the first instance in the instance-data resource.</summary>
    public int FirstInstance { get; }
}

internal static class VisualizerMatrixValidation
{
    public static bool IsFinite(Matrix4x4 matrix) =>
        float.IsFinite(matrix.M11) && float.IsFinite(matrix.M12) &&
        float.IsFinite(matrix.M13) && float.IsFinite(matrix.M14) &&
        float.IsFinite(matrix.M21) && float.IsFinite(matrix.M22) &&
        float.IsFinite(matrix.M23) && float.IsFinite(matrix.M24) &&
        float.IsFinite(matrix.M31) && float.IsFinite(matrix.M32) &&
        float.IsFinite(matrix.M33) && float.IsFinite(matrix.M34) &&
        float.IsFinite(matrix.M41) && float.IsFinite(matrix.M42) &&
        float.IsFinite(matrix.M43) && float.IsFinite(matrix.M44);
}
