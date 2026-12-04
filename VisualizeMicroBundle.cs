using TheSingularityWorkshop.MicroBundleDomain;

namespace TheSingularityWorkshop.Visualize;

/// <summary>
/// Exposes Visualize as a host-composable MicroBundle capability.
/// </summary>
/// <remarks>
/// The bundle declares the Visualize capability but does not construct a
/// <see cref="Visualizer"/> during composition. A host supplies the backend and
/// resource provider when it activates the capability, preserving host ownership
/// of graphics-device and resource lifetimes.
/// </remarks>
#if WORKSHOP_USE_REPOSITORY_SOURCES
public sealed class VisualizeMicroBundle : IPortableMicroBundle
#else
public sealed class VisualizeMicroBundle : IMicroBundle
#endif
{
    /// <summary>The canonical portable ontology for the Visualize capability.</summary>
    public const string Ontology = "TheSingularityWorkshop.Visualize";

    /// <summary>The provider contract identifier for host-created Visualizer instances.</summary>
    public const string VisualizerProviderId = "TheSingularityWorkshop.Visualize.Visualizer";

    /// <summary>Stable numeric identity used only by the MicroBundle runtime.</summary>
    /// <remarks>This value is not the portable ontology, repository handle, or FSM_COS platform slot.</remarks>
    public const ulong BundleId = 0x56495355414C0001UL;

    /// <summary>Creates the Visualize capability declaration.</summary>
    public VisualizeMicroBundle()
    {
        Descriptor = new MicroBundleDescriptor(
            BundleId,
            "0.1.0-alpha.1",
            providers: [new MicroBundleProvider(VisualizerProviderId)]);

        Dependencies = Array.Empty<MicroBundleDependencyRequest>();
#if WORKSHOP_USE_REPOSITORY_SOURCES
        PortableIdentity = new PortableMicroBundleReference(Ontology, Descriptor.Version);
        PortableDependencies = Array.Empty<PortableMicroBundleDependency>();
#endif
    }

    /// <summary>Gets the Domain runtime descriptor.</summary>
    public MicroBundleDescriptor Descriptor { get; }

    /// <summary>Gets the numeric runtime identity, not a portable identity.</summary>
    public ulong Id => Descriptor.Id;

    /// <summary>Gets the numeric runtime dependency requests.</summary>
    public IReadOnlyList<MicroBundleDependencyRequest> Dependencies { get; }

    /// <summary>Gets the runtime assembly identity assigned during composition.</summary>
    public ulong RuntimeId { get; private set; }

    /// <summary>Gets whether FSM_COS has completed loading this capability.</summary>
    public bool IsLoaded { get; private set; }

#if WORKSHOP_USE_REPOSITORY_SOURCES
    /// <summary>Gets the canonical portable ontology and exact artifact revision.</summary>
    public PortableMicroBundleReference PortableIdentity { get; }

    /// <summary>Gets the authoritative portable dependency declaration.</summary>
    public IReadOnlyList<PortableMicroBundleDependency> PortableDependencies { get; }
#endif

    /// <summary>
    /// Creates a Visualizer using backend and resource-provider instances supplied by the host.
    /// The returned Visualizer owns disposal of the supplied backend; the host controls when
    /// that disposal occurs by disposing the Visualizer.
    /// </summary>
    /// <exception cref="InvalidOperationException">The MicroBundle has not completed composition.</exception>
    public Visualizer CreateVisualizer(IVisualizerBackend backend, IVisualizerResourceProvider resources)
    {
        if (!IsLoaded)
            throw new InvalidOperationException("Visualize must be composed by FSM_COS before the host activates its Visualizer capability.");

        return new Visualizer(backend, resources);
    }

    /// <inheritdoc />
    public void Load(IMicroBundleLoadContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        RuntimeId = context.RuntimeId;
        IsLoaded = true;
    }

    /// <inheritdoc />
    public bool Arbitrate(IMicroBundleArbitrationContext context, int roundIndex)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegative(roundIndex);
        return false;
    }
}
