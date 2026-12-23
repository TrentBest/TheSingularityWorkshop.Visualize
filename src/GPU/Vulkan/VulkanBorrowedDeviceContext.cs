using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// Describes an externally owned Vulkan context that Visualize may borrow without taking ownership
/// of its instance, physical device, logical device, queue, or dispatch object.
/// </summary>
/// <remarks>
/// The host must keep every supplied handle and the dispatch object valid until the borrowed
/// <see cref="VulkanGpuDevice"/> and all Visualize-owned child resources have been disposed.
/// </remarks>
public sealed record VulkanBorrowedDeviceContext(
    Vk Api,
    Instance Instance,
    PhysicalDevice PhysicalDevice,
    Device Device,
    Queue GraphicsQueue,
    uint QueueFamilyIndex,
    object QueueSynchronization,
    uint QueueIndex = 0)
{
    /// <summary>Rejects incomplete handles before any Vulkan operation is attempted.</summary>
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Api);
        ArgumentNullException.ThrowIfNull(QueueSynchronization);
        if (Instance.Handle == 0)
            throw new ArgumentException("A borrowed Vulkan instance handle is required.", nameof(Instance));
        if (PhysicalDevice.Handle == 0)
            throw new ArgumentException("A borrowed Vulkan physical-device handle is required.", nameof(PhysicalDevice));
        if (Device.Handle == 0)
            throw new ArgumentException("A borrowed Vulkan logical-device handle is required.", nameof(Device));
        if (GraphicsQueue.Handle == 0)
            throw new ArgumentException("A borrowed Vulkan graphics-queue handle is required.", nameof(GraphicsQueue));
    }
}
