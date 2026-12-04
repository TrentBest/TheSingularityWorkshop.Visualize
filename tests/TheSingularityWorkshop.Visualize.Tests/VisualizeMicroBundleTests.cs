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

    [Fact]
    public void PortableIdentityIsSeparateFromNumericRuntimeIdentity()
    {
#if WORKSHOP_USE_REPOSITORY_SOURCES
        var bundle = new VisualizeMicroBundle();

        Assert.Equal(VisualizeMicroBundle.Ontology, bundle.PortableIdentity.Ontology);
        Assert.Equal(bundle.Descriptor.Version, bundle.PortableIdentity.Version);
        Assert.True(bundle.PortableIdentity.IsValid);
        Assert.Empty(bundle.PortableDependencies);
        Assert.NotEqual(bundle.Id.ToString(), bundle.PortableIdentity.Ontology);
#endif
    }

    [Fact]
    public void LoadingRecordsTheCompositionRuntimeWithoutCreatingGraphicsResources()
    {
        var bundle = new VisualizeMicroBundle();
        var context = new TestLoadContext();

        bundle.Load(context);

        Assert.Equal(42UL, bundle.RuntimeId);
        Assert.True(bundle.IsLoaded);
        Assert.False(context.WasUsed);
    }

    [Fact]
    public async Task VisualizerActivationFailsBeforeComposition()
    {
        var bundle = new VisualizeMicroBundle();
        await using var backend = new TestBackend();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            bundle.CreateVisualizer(backend, new VisualizerResourceCatalog()));

        Assert.Contains("must be composed by FSM_COS", exception.Message);
    }

    [Fact]
    public async Task VisualizerActivationUsesHostResourcesAndTransfersBackendDisposalToVisualizer()
    {
        var bundle = new VisualizeMicroBundle();
        bundle.Load(new TestLoadContext());
        var backend = new TestBackend();
        var resources = new VisualizerResourceCatalog();

        await using (var visualizer = bundle.CreateVisualizer(backend, resources))
        {
            Assert.Equal("test-backend", visualizer.Capabilities.BackendName);
            Assert.False(backend.IsDisposed);
        }

        Assert.True(backend.IsDisposed);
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

    private sealed class TestBackend : IVisualizerBackend
    {
        public bool IsDisposed { get; private set; }

        public VisualizerCapabilities Capabilities { get; } =
            new("test-backend", "test", false, false, false, false);

        public ValueTask<VisualizerFrameResult> RenderAsync(
            VisualizerFrame frame,
            IVisualizerResourceProvider resources,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("The activation test does not submit a frame.");

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class TestArbitrationContext(IMicroBundle bundle) : IMicroBundleArbitrationContext
    {
        public ulong RuntimeId => 42;
        public IReadOnlyList<IMicroBundle> Bundles { get; } = [bundle];
        public object? ExperienceContext => null;
    }
}
