using System.Reflection;
using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanBorrowedImageViewTests
{
    [Fact]
    public void Constructor_CapturesImmutableRenderTargetMetadata()
    {
        var target = CreateTarget();
        var constructor = typeof(VulkanBorrowedImageView).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: [typeof(VulkanGpuDevice), typeof(ImageView), typeof(VulkanBorrowedImageTarget)],
            modifiers: null);
        Assert.NotNull(constructor);

        var view = (VulkanBorrowedImageView)constructor!.Invoke([null!, default(ImageView), target]);

        Assert.Same(target.SwapchainGeneration, view.SwapchainGeneration);
        Assert.Equal(target.ImageIndex, view.ImageIndex);
        Assert.Equal(target.Extent, view.Extent);
        Assert.Equal(target.Format, view.Format);
        Assert.Equal(target.BaseMipLevel, view.BaseMipLevel);
        Assert.Equal(target.LevelCount, view.LevelCount);
        Assert.Equal(target.BaseArrayLayer, view.BaseArrayLayer);
        Assert.Equal(target.LayerCount, view.LayerCount);
        view.Dispose();
    }

    [Fact]
    public void RenderTargetDescription_RequiresDepthBeforeEnteringTheCurrentRenderer()
    {
        var type = typeof(VulkanBorrowedImageView).Assembly.GetType(
            "TheSingularityWorkshop.Visualize.GPU.Vulkan.VulkanRenderTargetDescription");
        Assert.NotNull(type);
        var constructor = type!.GetConstructors(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .SingleOrDefault(candidate => candidate.GetParameters().Length == 6);
        Assert.NotNull(constructor);
        var requireDepth = type.GetMethod("RequireDepthAttachment", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(requireDepth);

        var colorOnly = constructor!.Invoke(
            [new ImageView { Handle = 1 }, new Extent2D(1440, 1600), Format.R8G8B8A8Unorm, null, null, 1u]);
        var missingDepth = Assert.Throws<TargetInvocationException>(() => requireDepth!.Invoke(colorOnly, null));
        Assert.IsType<InvalidOperationException>(missingDepth.InnerException);

        var withDepth = constructor.Invoke(
            [
                new ImageView { Handle = 1 },
                new Extent2D(1440, 1600),
                Format.R8G8B8A8Unorm,
                new ImageView { Handle = 2 },
                Format.D32Sfloat,
                1u
            ]);
        requireDepth.Invoke(withDepth, null);
    }

    [Fact]
    public void OwnerDisposal_InvalidatesTheWrapperBeforeItsNativeViewIsDestroyed()
    {
        var target = CreateTarget();
        var constructor = typeof(VulkanBorrowedImageView).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: [typeof(VulkanGpuDevice), typeof(ImageView), typeof(VulkanBorrowedImageTarget)],
            modifiers: null);
        Assert.NotNull(constructor);

        var view = (VulkanBorrowedImageView)constructor!.Invoke([null!, default(ImageView), target]);
        var invalidate = typeof(VulkanBorrowedImageView).GetMethod(
            "InvalidateFromOwner",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(invalidate);

        invalidate!.Invoke(view, null);

        Assert.Throws<ObjectDisposedException>(view.ValidateForUse);
        Assert.Throws<ObjectDisposedException>(() => _ = view.Handle);

        // Disposing an already owner-invalidated wrapper is intentionally harmless.
        view.Dispose();
    }

    [Fact]
    public void BorrowedFrameRenderer_AcceptsPackedOrderedVisualizerFrameWorkload()
    {
        var method = typeof(VulkanGpuDevice).GetMethod(
            "RenderBorrowedFrameAsync",
            BindingFlags.Instance | BindingFlags.Public,
            binder: null,
            types:
            [
                typeof(VulkanBorrowedImageView),
                typeof(VulkanBorrowedDepthAttachment),
                typeof(TheSingularityWorkshop.Visualize.GPU.VisualizerFrameWorkload),
                typeof(ReadOnlyMemory<byte>),
                typeof(ReadOnlyMemory<byte>),
                typeof(CancellationToken)
            ],
            modifiers: null);

        Assert.NotNull(method);
        Assert.Equal(
            typeof(ValueTask<VulkanBorrowedRenderCompletion>),
            method!.ReturnType);
    }

    [Fact]
    public void BorrowedDepthAttachment_ValidatesGenerationImageExtentAndLayers()
    {
        var owner = (VulkanGpuDevice)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(VulkanGpuDevice));
        var generation = new object();
        var target = CreateTarget() with
        {
            SwapchainGeneration = generation,
            ImageIndex = 4,
            Extent = new Extent2D(1440, 1600),
            LayerCount = 2
        };
        var viewConstructor = typeof(VulkanBorrowedImageView).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: [typeof(VulkanGpuDevice), typeof(ImageView), typeof(VulkanBorrowedImageTarget)],
            modifiers: null);
        Assert.NotNull(viewConstructor);
        var view = (VulkanBorrowedImageView)viewConstructor!.Invoke(
            [owner, new ImageView { Handle = 11 }, target]);

        var depthConstructor = typeof(VulkanBorrowedDepthAttachment).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types:
            [
                typeof(VulkanGpuDevice), typeof(object), typeof(uint), typeof(Extent2D),
                typeof(uint), typeof(Image), typeof(DeviceMemory), typeof(ImageView),
                typeof(Format), typeof(ulong)
            ],
            modifiers: null);
        Assert.NotNull(depthConstructor);
        var depth = (VulkanBorrowedDepthAttachment)depthConstructor!.Invoke(
            [
                owner, generation, 4u, new Extent2D(1440, 1600), 2u,
                new Image { Handle = 21 }, new DeviceMemory { Handle = 22 },
                new ImageView { Handle = 23 }, Format.D32Sfloat, 4096ul
            ]);

        depth.ValidateFor(view);

        var descriptorType = typeof(VulkanBorrowedImageView).Assembly.GetType(
            "TheSingularityWorkshop.Visualize.GPU.Vulkan.VulkanRenderTargetDescription");
        Assert.NotNull(descriptorType);
        var fromBorrowed = descriptorType!.GetMethod(
            "FromBorrowedColor",
            BindingFlags.Static | BindingFlags.Public,
            binder: null,
            types: [typeof(VulkanBorrowedImageView), typeof(VulkanBorrowedDepthAttachment)],
            modifiers: null);
        Assert.NotNull(fromBorrowed);
        var renderTarget = fromBorrowed!.Invoke(null, [view, depth]);
        var requireDepth = descriptorType.GetMethod("RequireDepthAttachment", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(requireDepth);
        requireDepth!.Invoke(renderTarget, null);

        var otherGeneration = CreateDepth(owner, new object(), 4, new Extent2D(1440, 1600), 2, 31);
        Assert.Throws<ArgumentException>(() => otherGeneration.ValidateFor(view));

        var wrongExtent = CreateDepth(owner, generation, 4, new Extent2D(1440, 1599), 2, 41);
        Assert.Throws<ArgumentException>(() => wrongExtent.ValidateFor(view));

        var wrongIndex = CreateDepth(owner, generation, 5, new Extent2D(1440, 1600), 2, 51);
        Assert.Throws<ArgumentException>(() => wrongIndex.ValidateFor(view));

        var otherOwner = (VulkanGpuDevice)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(VulkanGpuDevice));
        var wrongOwner = CreateDepth(otherOwner, generation, 4, new Extent2D(1440, 1600), 2, 71);
        Assert.Throws<ArgumentException>(() => wrongOwner.ValidateFor(view));

        var wrongLayers = CreateDepth(owner, generation, 4, new Extent2D(1440, 1600), 1, 61);
        Assert.Throws<ArgumentException>(() => wrongLayers.ValidateFor(view));

    }

    private static VulkanBorrowedDepthAttachment CreateDepth(
        VulkanGpuDevice owner,
        object generation,
        uint imageIndex,
        Extent2D extent,
        uint layers,
        ulong handleBase)
    {
        var constructor = typeof(VulkanBorrowedDepthAttachment).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types:
            [
                typeof(VulkanGpuDevice), typeof(object), typeof(uint), typeof(Extent2D), typeof(uint),
                typeof(Image), typeof(DeviceMemory), typeof(ImageView), typeof(Format), typeof(ulong)
            ],
            modifiers: null);
        Assert.NotNull(constructor);
        return (VulkanBorrowedDepthAttachment)constructor!.Invoke(
            [
                owner, generation, imageIndex, extent, layers,
                new Image { Handle = handleBase },
                new DeviceMemory { Handle = handleBase + 1 },
                new ImageView { Handle = handleBase + 2 },
                Format.D32Sfloat, 4096ul
            ]);
    }

    private sealed class AlwaysUsableLease : IVulkanBorrowedImageLease
    {
        public bool IsUsableFor(object swapchainGeneration, uint imageIndex) => true;
    }

    private static VulkanBorrowedImageTarget CreateTarget()
    {
        return new VulkanBorrowedImageTarget(
            new Image { Handle = 1 },
            Format.R8G8B8A8Unorm,
            new Extent2D(1440, 1600),
            ImageAspectFlags.ColorBit,
            BaseMipLevel: 1,
            LevelCount: 2,
            BaseArrayLayer: 3,
            LayerCount: 2,
            SwapchainGeneration: new object(),
            ImageIndex: 4,
            AcquisitionLease: new AlwaysUsableLease(),
            QueueFamilyIndex: 2,
            RuntimeLayout: ImageLayout.ColorAttachmentOptimal)
        {
            DeclaredUsage = ImageUsageFlags.ColorAttachmentBit
        };
    }
}
