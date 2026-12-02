using TheSingularityWorkshop.MicroBundleDomain;

namespace TheSingularityWorkshop.Visualize;

/// <summary>
/// Exposes Visualize as a host-composable MicroBundle capability.
/// </summary>
/// <remarks>
/// The bundle declares the Visualize capability but does not construct a
/// <see cref="Visualizer"/>. A host must supply the backend and resource provider,
/// preserving host ownership of graphics-device and resource lifetimes.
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

#if WORKSHOP_USE_REPOSITORY_SOURCES
    /// <summary>Gets the canonical portable ontology and exact artifact revision.</summary>
    public PortableMicroBundleReference PortableIdentity { get; }

    /// <summary>Gets the authoritative portable dependency declaration.</summary>
    public IReadOnlyList<PortableMicroBundleDependency> PortableDependencies { get; }
#endif

    /// <inheritdoc />
    public void Load(IMicroBundleLoadContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        // The host owns Visualizer construction because it owns the backend and resource provider.
    }

    /// <inheritdoc />
    public bool Arbitrate(IMicroBundleArbitrationContext context, int roundIndex)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegative(roundIndex);
        return false;
    }
}
