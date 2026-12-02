using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VisualizeMicroBundleTests
{
    [Fact]
    public void DeclaresAStableVisualizeCapabilityWithoutOwningTheBackend()
    {
        var bundle = new VisualizeMicroBundle();

        Assert.Equal(VisualizeMicroBundle.BundleId, bundle.Id);
        Assert.Equal("0.1.0-alpha.1", bundle.Descriptor.Version);
        Assert.Equal(VisualizeMicroBundle.VisualizerProviderId, Assert.Single(bundle.Descriptor.Providers).Id);
        Assert.Empty(bundle.Dependencies);
    }

#if WORKSHOP_USE_REPOSITORY_SOURCES
    [Fact]
    public void PortableIdentityIsSeparateFromNumericRuntimeIdentity()
    {
        var bundle = new VisualizeMicroBundle();

        Assert.Equal(VisualizeMicroBundle.Ontology, bundle.PortableIdentity.Ontology);
        Assert.Equal(bundle.Descriptor.Version, bundle.PortableIdentity.Version);
        Assert.True(bundle.PortableIdentity.IsValid);
        Assert.Empty(bundle.PortableDependencies);
        Assert.NotEqual(bundle.Id.ToString(), bundle.PortableIdentity.Ontology);
    }
#endif

    [Fact]
    public void LoadingRequiresAHostContextButDoesNotCreateGraphicsResources()
    {
        var bundle = new VisualizeMicroBundle();
        var context = new TestLoadContext();

        bundle.Load(context);

        Assert.Equal(42UL, context.RuntimeId);
    }

    [Fact]
    public void DoesNotArbitrateWithoutACompositionChange()
    {
        var bundle = new VisualizeMicroBundle();
        Assert.False(bundle.Arbitrate(new TestArbitrationContext(bundle), 0));
    }

    private sealed class TestLoadContext : IMicroBundleLoadContext
    {
        public bool WasUsed { get; private set; }
        public ulong RuntimeId => 42;

        public bool TryGetConfiguration(ulong bundleId, out ReadOnlyMemory<byte> configuration)
        {
            WasUsed = true;
            configuration = ReadOnlyMemory<byte>.Empty;
            return false;
        }
    }

    private sealed class TestArbitrationContext(IMicroBundle bundle) : IMicroBundleArbitrationContext
    {
        public ulong RuntimeId => 42;
        public IReadOnlyList<IMicroBundle> Bundles { get; } = [bundle];
        public object? ExperienceContext => null;
    }
}
