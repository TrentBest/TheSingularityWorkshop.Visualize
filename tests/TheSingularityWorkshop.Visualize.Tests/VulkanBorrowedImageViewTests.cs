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
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(depthConstructor);
        var depth = (VulkanBorrowedDepthAttachment)depthConstructor!.Invoke(
            [
                owner, generation, 4u, new Extent2D(1440, 1600), 2u,
                new Image { Handle = 21 }, new DeviceMemory { Handle = 22 },
                new ImageView { Handle = 23 }, Format.D32Sfloat, 4096ul
            ]);

        depth.ValidateFor(view);

        var otherGeneration = new VulkanBorrowedDepthAttachment(
            owner, new object(), 4, new Extent2D(1440, 1600), 2,
            new Image { Handle = 31 }, new DeviceMemory { Handle = 32 },
            new ImageView { Handle = 33 }, Format.D32Sfloat, 4096);
        Assert.Throws<ArgumentException>(() => otherGeneration.ValidateFor(view));

        var wrongExtent = new VulkanBorrowedDepthAttachment(
            owner, generation, 4, new Extent2D(1440, 1599), 2,
            new Image { Handle = 41 }, new DeviceMemory { Handle = 42 },
            new ImageView { Handle = 43 }, Format.D32Sfloat, 4096);
        Assert.Throws<ArgumentException>(() => wrongExtent.ValidateFor(view));

        var wrongIndex = new VulkanBorrowedDepthAttachment(
            owner, generation, 5, new Extent2D(1440, 1600), 2,
            new Image { Handle = 51 }, new DeviceMemory { Handle = 52 },
            new ImageView { Handle = 53 }, Format.D32Sfloat, 4096);
        Assert.Throws<ArgumentException>(() => wrongIndex.ValidateFor(view));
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
