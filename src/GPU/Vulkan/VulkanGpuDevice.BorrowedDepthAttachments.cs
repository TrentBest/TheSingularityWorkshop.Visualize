using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

public sealed unsafe partial class VulkanGpuDevice
{
    private readonly HashSet<VulkanBorrowedDepthAttachment> _borrowedDepthAttachments = [];

    /// <summary>
    /// Allocates a Visualize-owned depth attachment paired with one currently leased runtime color image.
    /// </summary>
    /// <remarks>
    /// The depth image is private to Visualize and is scoped to the borrowed color image's exact
    /// swapchain generation and image index. The host must dispose generation resources only after
    /// all referencing GPU work has completed and before destroying the OpenXR swapchain.
    /// </remarks>
    public VulkanBorrowedDepthAttachment CreateBorrowedDepthAttachment(VulkanBorrowedImageView colorImage)
    {
        ArgumentNullException.ThrowIfNull(colorImage);
        lock (_sync)
        {
            ThrowIfDisposed();
            colorImage.ValidateForUse();
            if (!_borrowedImageViews.Contains(colorImage))
                throw new ArgumentException("The color view is not a live borrowed image view owned by this Vulkan device.", nameof(colorImage));

            var existing = _borrowedDepthAttachments.SingleOrDefault(item =>
                ReferenceEquals(item.SwapchainGeneration, colorImage.SwapchainGeneration) &&
                item.ImageIndex == colorImage.ImageIndex);
            if (existing is not null)
            {
                existing.ValidateFor(colorImage);
                return existing;
            }

            var format = SelectOffscreenDepthFormat();
            _vk.GetPhysicalDeviceFormatProperties(_physicalDevice, format, out var formatProperties);
            if ((formatProperties.OptimalTilingFeatures & FormatFeatureFlags.DepthStencilAttachmentBit) == 0)
                throw new NotSupportedException($"Depth format {format} is not supported for optimal-tiling depth attachments.");

            Image image = default;
            DeviceMemory memory = default;
            ImageView view = default;
            var imageCreated = false;
            var memoryAllocated = false;
            var viewCreated = false;
            ulong allocationSize = 0;

            try
            {
                var imageInfo = new ImageCreateInfo
                {
                    SType = StructureType.ImageCreateInfo,
                    ImageType = ImageType.Type2D,
                    Format = format,
                    Extent = new Extent3D(colorImage.Extent.Width, colorImage.Extent.Height, 1),
                    MipLevels = 1,
                    ArrayLayers = colorImage.LayerCount,
                    Samples = SampleCountFlags.Count1Bit,
                    Tiling = ImageTiling.Optimal,
                    Usage = ImageUsageFlags.DepthStencilAttachmentBit,
                    SharingMode = SharingMode.Exclusive,
                    InitialLayout = ImageLayout.Undefined
                };
                var createResult = _vk.CreateImage(_device, &imageInfo, null, out image);
                if (createResult != Result.Success)
                    throw new InvalidOperationException($"Borrowed-target depth image creation failed: {createResult}.");
                imageCreated = true;

                _vk.GetImageMemoryRequirements(_device, image, out var requirements);
                allocationSize = requirements.Size;
                _vk.GetPhysicalDeviceMemoryProperties(_physicalDevice, out var memoryProperties);
                var memoryTypeIndex = VulkanMemoryTypeSelector.Find(
                    memoryProperties,
                    requirements.MemoryTypeBits,
                    MemoryPropertyFlags.DeviceLocalBit);
                var allocationInfo = new MemoryAllocateInfo
                {
                    SType = StructureType.MemoryAllocateInfo,
                    AllocationSize = requirements.Size,
                    MemoryTypeIndex = memoryTypeIndex
                };
                var allocationResult = _vk.AllocateMemory(_device, &allocationInfo, null, out memory);
                if (allocationResult != Result.Success)
                    throw new InvalidOperationException($"Borrowed-target depth memory allocation failed: {allocationResult}.");
                memoryAllocated = true;

                var bindResult = _vk.BindImageMemory(_device, image, memory, 0);
                if (bindResult != Result.Success)
                    throw new InvalidOperationException($"Borrowed-target depth memory binding failed: {bindResult}.");

                var viewInfo = new ImageViewCreateInfo
                {
                    SType = StructureType.ImageViewCreateInfo,
                    Image = image,
                    ViewType = colorImage.LayerCount > 1 ? ImageViewType.Type2DArray : ImageViewType.Type2D,
                    Format = format,
                    Components = new ComponentMapping(
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity),
                    SubresourceRange = new ImageSubresourceRange(
                        ImageAspectFlags.DepthBit, 0, 1, 0, colorImage.LayerCount)
                };
                var viewResult = _vk.CreateImageView(_device, &viewInfo, null, out view);
                if (viewResult != Result.Success)
                    throw new InvalidOperationException($"Borrowed-target depth image-view creation failed: {viewResult}.");
                viewCreated = true;

                var attachment = new VulkanBorrowedDepthAttachment(
                    this, colorImage.SwapchainGeneration, colorImage.ImageIndex,
                    colorImage.Extent, colorImage.LayerCount,
                    image, memory, view, format, allocationSize);
                _borrowedDepthAttachments.Add(attachment);
                return attachment;
            }
            catch
            {
                if (viewCreated)
                    _vk.DestroyImageView(_device, view, null);
                if (imageCreated)
                    _vk.DestroyImage(_device, image, null);
                if (memoryAllocated)
                    _vk.FreeMemory(_device, memory, null);
                throw;
            }
        }
    }

    /// <summary>Disposes all Visualize-owned depth attachments for one retired swapchain generation.</summary>
    /// <remarks>The host must first prove that all GPU work referencing the generation has completed.</remarks>
    public void DisposeBorrowedDepthAttachments(object swapchainGeneration)
    {
        ArgumentNullException.ThrowIfNull(swapchainGeneration);
        lock (_sync)
        {
            ThrowIfDisposed();
            foreach (var attachment in _borrowedDepthAttachments
                         .Where(item => ReferenceEquals(item.SwapchainGeneration, swapchainGeneration))
                         .ToArray())
            {
                attachment.DestroyNative(_vk, _device);
                _borrowedDepthAttachments.Remove(attachment);
            }
        }
    }

    internal void DisposeBorrowedDepthAttachment(VulkanBorrowedDepthAttachment attachment)
    {
        lock (_sync)
        {
            if (_disposed || !_borrowedDepthAttachments.Remove(attachment))
                return;
            attachment.DestroyNative(_vk, _device);
        }
    }

    private void DisposeAllBorrowedDepthAttachments()
    {
        foreach (var attachment in _borrowedDepthAttachments)
            attachment.DestroyNative(_vk, _device);
        _borrowedDepthAttachments.Clear();
    }
}
