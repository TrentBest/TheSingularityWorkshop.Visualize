using Silk.NET.Vulkan;
using VulkanBuffer = Silk.NET.Vulkan.Buffer;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>A device-owned Vulkan buffer and its dedicated memory allocation.</summary>
/// <remarks>Native handles remain internal to the Vulkan adapter.</remarks>
internal sealed unsafe class VulkanGpuBuffer : IGpuBuffer
{
    private readonly VulkanGpuDevice _owner;
    private volatile bool _isDisposed;

    internal VulkanGpuBuffer(
        VulkanGpuDevice owner,
        VulkanBuffer buffer,
        DeviceMemory memory,
        GpuBufferDescriptor descriptor,
        MemoryPropertyFlags memoryProperties,
        ulong allocationSize)
    {
        _owner = owner;
        NativeBuffer = buffer;
        NativeMemory = memory;
        Descriptor = descriptor;
        MemoryProperties = memoryProperties;
        AllocationSize = allocationSize;
    }

    /// <inheritdoc />
    public GpuBufferDescriptor Descriptor { get; }

    /// <inheritdoc />
    public bool IsDisposed => _isDisposed;

    internal VulkanGpuDevice Owner => _owner;

    internal VulkanBuffer NativeBuffer { get; private set; }

    internal DeviceMemory NativeMemory { get; private set; }

    internal MemoryPropertyFlags MemoryProperties { get; }

    internal ulong AllocationSize { get; }

    /// <summary>Destroys the allocation while the owning logical device is still alive.</summary>
    internal void DestroyNative(Vk vk, Device device)
    {
        if (_isDisposed)
            return;

        if (NativeBuffer.Handle != 0)
        {
            vk.DestroyBuffer(device, NativeBuffer, null);
            NativeBuffer = default;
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
        _owner.DisposeBuffer(this);
        return ValueTask.CompletedTask;
    }
}
