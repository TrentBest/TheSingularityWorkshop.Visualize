using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>A device-owned offscreen color image, device-local allocation, and color image view.</summary>
/// <remarks>The initial layout is undefined. This resource does not submit rendering or transition commands.</remarks>
public sealed unsafe class VulkanOffscreenImage : IAsyncDisposable
{
    private readonly VulkanGpuDevice _owner;
    private bool _isDisposed;
    private ImageLayout _currentLayout = ImageLayout.Undefined;

    internal VulkanOffscreenImage(
        VulkanGpuDevice owner,
        Image image,
        DeviceMemory memory,
        ImageView view,
        uint width,
        uint height,
        Format format,
        ulong allocationSize)
    {
        _owner = owner;
        NativeImage = image;
        NativeMemory = memory;
        NativeView = view;
        Width = width;
        Height = height;
        Format = format;
        AllocationSize = allocationSize;
    }

    /// <summary>Gets the image width in pixels.</summary>
    public uint Width { get; }

    /// <summary>Gets the image height in pixels.</summary>
    public uint Height { get; }

    /// <summary>Gets the selected Vulkan pixel format.</summary>
    public Format Format { get; }

    /// <summary>Gets the last fence-completed Vulkan image layout.</summary>
    public ImageLayout CurrentLayout => _currentLayout;

    /// <summary>Gets whether this resource has been disposed.</summary>
    public bool IsDisposed => _isDisposed;

    internal VulkanGpuDevice Owner => _owner;

    internal void SetCurrentLayout(ImageLayout layout) => _currentLayout = layout;

    internal Image NativeImage { get; private set; }

    internal DeviceMemory NativeMemory { get; private set; }

    internal ImageView NativeView { get; private set; }

    internal ulong AllocationSize { get; }

    internal void DestroyNative(Vk vk, Device device)
    {
        if (_isDisposed)
            return;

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

        _isDisposed = true;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        _owner.DisposeImage(this);
        return ValueTask.CompletedTask;
    }
}
