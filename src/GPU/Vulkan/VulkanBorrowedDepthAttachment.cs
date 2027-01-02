using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// A Visualize-owned depth image for one runtime swapchain generation and image index.
/// The corresponding color image remains owned by the OpenXR host/runtime.
/// </summary>
/// <remarks>
/// The host must wait for all GPU work that references this attachment before disposing it or
/// retiring its swapchain generation. The attachment is not an OpenXR swapchain image.
/// </remarks>
public sealed class VulkanBorrowedDepthAttachment : IDisposable
{
    private VulkanGpuDevice? _owner;

    internal VulkanBorrowedDepthAttachment(
        VulkanGpuDevice owner,
        object swapchainGeneration,
        uint imageIndex,
        Extent2D extent,
        uint layerCount,
        Image image,
        DeviceMemory memory,
        ImageView view,
        Format format,
        ulong allocationSize)
    {
        _owner = owner;
        SwapchainGeneration = swapchainGeneration;
        ImageIndex = imageIndex;
        Extent = extent;
        LayerCount = layerCount;
        NativeImage = image;
        NativeMemory = memory;
        NativeView = view;
        Format = format;
        AllocationSize = allocationSize;
    }

    /// <summary>Gets the opaque host generation identity for which this attachment was allocated.</summary>
    public object SwapchainGeneration { get; }

    /// <summary>Gets the runtime color-image index paired with this depth attachment.</summary>
    public uint ImageIndex { get; }

    /// <summary>Gets the pixel extent shared with the paired color image.</summary>
    public Extent2D Extent { get; }

    /// <summary>Gets the number of array layers allocated for the paired color image.</summary>
    public uint LayerCount { get; }

    /// <summary>Gets the selected depth format.</summary>
    public Format Format { get; }

    /// <summary>Gets the Vulkan allocation size in bytes.</summary>
    public ulong AllocationSize { get; }

    /// <summary>Gets whether this attachment has been disposed or retired by its owner.</summary>
    public bool IsDisposed => _owner is null;

    internal Image NativeImage { get; private set; }
    internal DeviceMemory NativeMemory { get; private set; }
    internal ImageView NativeView { get; private set; }

    /// <summary>Validates that this depth resource belongs to the exact borrowed color image.</summary>
    public void ValidateFor(VulkanBorrowedImageView colorImage)
    {
        ArgumentNullException.ThrowIfNull(colorImage);
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        colorImage.ValidateForUse();
        if (!ReferenceEquals(_owner, colorImage.Owner))
            throw new ArgumentException("The depth attachment and color view must belong to the same Visualize Vulkan device.", nameof(colorImage));
        if (!ReferenceEquals(SwapchainGeneration, colorImage.SwapchainGeneration) ||
            ImageIndex != colorImage.ImageIndex)
            throw new ArgumentException("The depth attachment belongs to a different swapchain generation or image index.", nameof(colorImage));
        if (Extent.Width != colorImage.Extent.Width || Extent.Height != colorImage.Extent.Height ||
            LayerCount != colorImage.LayerCount)
            throw new ArgumentException("The depth attachment extent and layer count must match the borrowed color image.", nameof(colorImage));
    }

    /// <summary>Destroys the Visualize-owned depth view, image, and allocation.</summary>
    public void Dispose()
    {
        var owner = Interlocked.Exchange(ref _owner, null);
        owner?.DisposeBorrowedDepthAttachment(this);
    }

    internal unsafe void DestroyNative(Vk vk, Device device)
    {
        if (NativeView.Handle != 0)
        {
            vk.DestroyImageView(device, NativeView, null);
            NativeView = default;
        }
        if (NativeImage.Handle != 0)
        {
            vk.DestroyImage(device, NativeImage, null);
            NativeImage = default;
        }
        if (NativeMemory.Handle != 0)
        {
            vk.FreeMemory(device, NativeMemory, null);
            NativeMemory = default;
        }
        Interlocked.Exchange(ref _owner, null);
    }
}
