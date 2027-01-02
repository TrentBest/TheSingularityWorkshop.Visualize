using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// Describes the attachment views and dimensions used to build a graphics framebuffer.
/// The descriptor never owns the referenced images or views.
/// </summary>
/// <remarks>
/// Owned offscreen targets provide both color and depth attachments. Runtime-borrowed targets
/// provide only their color view; their depth attachment must be supplied by a separate
/// generation-scoped Visualize resource before they can enter the current depth-tested renderer.
/// </remarks>
internal readonly record struct VulkanRenderTargetDescription(
    ImageView ColorView,
    Extent2D Extent,
    Format ColorFormat,
    ImageView? DepthView,
    Format? DepthFormat,
    uint LayerCount)
{
    public static VulkanRenderTargetDescription FromOffscreen(VulkanOffscreenImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.IsDisposed)
            throw new ObjectDisposedException(nameof(VulkanOffscreenImage));
        if (image.NativeView.Handle == 0 || image.NativeDepthView.Handle == 0)
            throw new InvalidOperationException("The offscreen render target is missing a live attachment view.");
        if (image.Width == 0 || image.Height == 0)
            throw new ArgumentException("The offscreen render target extent must be non-zero.", nameof(image));

        return new VulkanRenderTargetDescription(
            image.NativeView,
            new Extent2D(image.Width, image.Height),
            image.Format,
            image.NativeDepthView,
            image.DepthFormat,
            1);
    }

    public static VulkanRenderTargetDescription FromBorrowedColor(VulkanBorrowedImageView image)
    {
        ArgumentNullException.ThrowIfNull(image);
        image.ValidateForUse();
        if (image.Extent.Width == 0 || image.Extent.Height == 0)
            throw new ArgumentException("The borrowed render target extent must be non-zero.", nameof(image));
        if (image.LayerCount == 0)
            throw new ArgumentException("The borrowed render target must expose at least one layer.", nameof(image));

        return new VulkanRenderTargetDescription(
            image.Handle,
            image.Extent,
            image.Format,
            null,
            null,
            image.LayerCount);
    }

    public static VulkanRenderTargetDescription FromBorrowedColor(
        VulkanBorrowedImageView image,
        VulkanBorrowedDepthAttachment depth)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(depth);
        image.ValidateForUse();
        depth.ValidateFor(image);

        return new VulkanRenderTargetDescription(
            image.Handle,
            image.Extent,
            image.Format,
            depth.NativeView,
            depth.Format,
            image.LayerCount);
    }

    public void RequireDepthAttachment()
    {
        if (DepthView is null || DepthFormat is null || DepthView.Value.Handle == 0 ||
            DepthFormat.Value == Format.Undefined)
            throw new InvalidOperationException(
                "This renderer requires a live depth attachment; borrowed color targets need a generation-scoped depth resource first.");
    }
}
