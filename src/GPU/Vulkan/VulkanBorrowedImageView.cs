using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// A Visualize-owned image view over a host/runtime-owned Vulkan image.
/// Disposing this object destroys only the image view, never the underlying image.
/// </summary>
public sealed class VulkanBorrowedImageView : IDisposable
{
    private VulkanGpuDevice? _owner;
    private readonly IVulkanBorrowedImageLease _acquisitionLease;

    internal VulkanBorrowedImageView(
        VulkanGpuDevice owner,
        ImageView handle,
        object generation,
        uint imageIndex,
        IVulkanBorrowedImageLease acquisitionLease)
    {
        _owner = owner;
        Handle = handle;
        SwapchainGeneration = generation;
        ImageIndex = imageIndex;
        _acquisitionLease = acquisitionLease ?? throw new ArgumentNullException(nameof(acquisitionLease));
    }

    /// <summary>Gets the native image-view handle owned by Visualize.</summary>
    public ImageView Handle { get; }

    /// <summary>Gets the swapchain generation for which this view was created.</summary>
    public object SwapchainGeneration { get; }

    /// <summary>Gets the runtime swapchain image index referenced by this view.</summary>
    public uint ImageIndex { get; }

    /// <summary>Destroys the Visualize-owned image view. The host must ensure GPU use has completed.</summary>
    public void Dispose()
    {
        var owner = Interlocked.Exchange(ref _owner, null);
        owner?.DisposeBorrowedImageView(this);
    }

    internal bool IsDisposed => _owner is null;

    /// <summary>Revalidates that the runtime still owns a live acquisition for this image.</summary>
    /// <exception cref="ObjectDisposedException">The Visualize image view has been disposed.</exception>
    /// <exception cref="InvalidOperationException">The runtime acquisition is no longer usable.</exception>
    internal void ValidateAcquisitionLease()
    {
        if (_owner is null)
            throw new ObjectDisposedException(nameof(VulkanBorrowedImageView));
        if (!_acquisitionLease.IsUsableFor(SwapchainGeneration, ImageIndex))
            throw new InvalidOperationException("The runtime acquisition lease is no longer valid for this borrowed Vulkan image view.");
    }
}
