using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

public sealed unsafe partial class VulkanGpuDevice
{
    private readonly HashSet<VulkanBorrowedImageView> _borrowedImageViews = [];

    /// <summary>Creates a Visualize-owned image view over one currently leased runtime-owned image.</summary>
    /// <remarks>
    /// The runtime image and its memory remain host-owned. The returned view must be disposed only
    /// after all GPU commands using it have completed and before the host destroys its swapchain.
    /// Visualize does not transition the image layout or change queue-family ownership.
    /// </remarks>
    public VulkanBorrowedImageView CreateBorrowedImageView(VulkanBorrowedImageTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        lock (_sync)
        {
            ThrowIfDisposed();
            target.ValidateForColorAttachment();
            if (target.QueueFamilyIndex != QueueFamilyIndex)
                throw new ArgumentException("The borrowed image queue family must match this Visualize device.", nameof(target));

            // VkImage usage is not queryable from an external image handle. The host supplies
            // the creation-usage proof; the physical device must independently support the format.
            _vk.GetPhysicalDeviceFormatProperties(_physicalDevice, target.Format, out var formatProperties);
            if ((formatProperties.OptimalTilingFeatures & FormatFeatureFlags.ColorAttachmentBit) == 0)
                throw new NotSupportedException(
                    $"The borrowed image format {target.Format} does not support optimal-tiling color attachments on this Vulkan device.");

            var viewInfo = new ImageViewCreateInfo
            {
                SType = StructureType.ImageViewCreateInfo,
                Image = target.Image,
                ViewType = target.LayerCount > 1 ? ImageViewType.Type2DArray : ImageViewType.Type2D,
                Format = target.Format,
                Components = new ComponentMapping(
                    ComponentSwizzle.Identity,
                    ComponentSwizzle.Identity,
                    ComponentSwizzle.Identity,
                    ComponentSwizzle.Identity),
                SubresourceRange = new ImageSubresourceRange(
                    target.Aspect,
                    target.BaseMipLevel,
                    target.LevelCount,
                    target.BaseArrayLayer,
                    target.LayerCount)
            };

            var result = _vk.CreateImageView(_device, &viewInfo, null, out var handle);
            if (result != Result.Success)
                throw new InvalidOperationException($"Borrowed Vulkan image-view creation failed: {result}.");

            var view = new VulkanBorrowedImageView(this, handle, target.SwapchainGeneration, target.ImageIndex, target.AcquisitionLease);
            _borrowedImageViews.Add(view);
            return view;
        }
    }

    internal void DisposeBorrowedImageView(VulkanBorrowedImageView view)
    {
        lock (_sync)
        {
            if (_disposed || !_borrowedImageViews.Remove(view))
                return;

            _vk.DestroyImageView(_device, view.NativeHandle, null);
        }
    }
}
