using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// A Visualize-owned image view over a host/runtime-owned Vulkan image.
/// Disposing this object destroys only the image view, never the underlying image.
/// </summary>
public sealed class VulkanBorrowedImageView : IDisposable
{
    private VulkanGpuDevice? _owner;

    internal VulkanBorrowedImageView(VulkanGpuDevice owner, ImageView handle, object generation, uint imageIndex)
    {
        _owner = owner;
        Handle = handle;
        SwapchainGeneration = generation;
        ImageIndex = imageIndex;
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
}
