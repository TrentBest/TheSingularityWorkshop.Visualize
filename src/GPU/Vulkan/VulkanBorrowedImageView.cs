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
    private readonly ImageView _handle;

    internal VulkanBorrowedImageView(
        VulkanGpuDevice owner,
        ImageView handle,
        VulkanBorrowedImageTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        _owner = owner;
        _handle = handle;
        SwapchainGeneration = target.SwapchainGeneration;
        ImageIndex = target.ImageIndex;
        Extent = target.Extent;
        Format = target.Format;
        BaseMipLevel = target.BaseMipLevel;
        LevelCount = target.LevelCount;
        BaseArrayLayer = target.BaseArrayLayer;
        LayerCount = target.LayerCount;
        _acquisitionLease = target.AcquisitionLease;
    }

    /// <summary>Gets the native image-view handle owned by Visualize while its runtime lease is live.</summary>
    /// <remarks>Reading the handle revalidates the exact swapchain generation and acquired image index.</remarks>
    public ImageView Handle
    {
        get
        {
            ValidateAcquisitionLease();
            return _handle;
        }
    }

    /// <summary>Validates that this view is still safe to reference in newly recorded GPU work.</summary>
    public void ValidateForUse() => ValidateAcquisitionLease();

    // Disposal must still be able to destroy our view after the host has released its image.
    // This is intentionally never exposed to callers.
    internal ImageView NativeHandle => _handle;

    /// <summary>Gets the swapchain generation for which this view was created.</summary>
    public object SwapchainGeneration { get; }

    /// <summary>Gets the runtime swapchain image index referenced by this view.</summary>
    public uint ImageIndex { get; }

    /// <summary>Gets the target extent captured when this view was created.</summary>
    public Extent2D Extent { get; }

    /// <summary>Gets the target format captured when this view was created.</summary>
    public Format Format { get; }

    /// <summary>Gets the first mip level represented by this view.</summary>
    public uint BaseMipLevel { get; }

    /// <summary>Gets the number of mip levels represented by this view.</summary>
    public uint LevelCount { get; }

    /// <summary>Gets the first array layer represented by this view.</summary>
    public uint BaseArrayLayer { get; }

    /// <summary>Gets the number of array layers represented by this view.</summary>
    public uint LayerCount { get; }

    /// <summary>Destroys the Visualize-owned image view. The host must ensure GPU use has completed.</summary>
    public void Dispose()
    {
        var owner = Interlocked.Exchange(ref _owner, null);
        owner?.DisposeBorrowedImageView(this);
    }

    /// <summary>Invalidates this wrapper when its owning Visualize device destroys the native view.</summary>
    internal void InvalidateFromOwner() => Interlocked.Exchange(ref _owner, null);

    internal bool IsDisposed => _owner is null;

    internal VulkanGpuDevice? Owner => _owner;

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
