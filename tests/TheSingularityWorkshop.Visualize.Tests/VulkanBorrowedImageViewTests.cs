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
            .SingleOrDefault(candidate =>
            {
                var parameters = candidate.GetParameters();
                return parameters.Length == 6 &&
                    parameters.Select(parameter => parameter.Name).SequenceEqual(
                        ["ColorView", "Extent", "ColorFormat", "DepthView", "DepthFormat", "LayerCount"],
                        StringComparer.Ordinal);
            });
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
