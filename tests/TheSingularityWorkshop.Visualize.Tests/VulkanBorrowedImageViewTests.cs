using System.Reflection;
using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanBorrowedImageViewTests
{
    [Fact]
    public void OwnerDisposal_InvalidatesTheWrapperBeforeItsNativeViewIsDestroyed()
    {
        var generation = new object();
        var constructor = typeof(VulkanBorrowedImageView).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types:
            [
                typeof(VulkanGpuDevice),
                typeof(ImageView),
                typeof(object),
                typeof(uint),
                typeof(IVulkanBorrowedImageLease)
            ],
            modifiers: null);
        Assert.NotNull(constructor);

        var view = (VulkanBorrowedImageView)constructor!.Invoke(
        [
            null!,
            default(ImageView),
            generation,
            0u,
            new AlwaysUsableLease()
        ]);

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
}
