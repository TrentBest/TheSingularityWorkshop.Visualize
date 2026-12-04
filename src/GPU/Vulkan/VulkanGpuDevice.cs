using System.Runtime.InteropServices;
using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// Creates and owns a Vulkan logical device for one explicitly selected adapter.
/// </summary>
/// <remarks>
/// This first execution slice establishes device and queue ownership only. Buffer allocation,
/// command submission, and workload execution are deliberately not reported as supported yet.
/// </remarks>
public sealed unsafe class VulkanGpuDevice : IGpuDevice
{
    private readonly Vk _vk;
    private readonly Instance _instance;
    private readonly Device _device;
    private bool _disposed;

    private VulkanGpuDevice(
        Vk vk,
        Instance instance,
        Device device,
        Queue graphicsQueue,
        uint queueFamilyIndex,
        GpuDeviceInfo info)
    {
        _vk = vk;
        _instance = instance;
        _device = device;
        GraphicsQueue = graphicsQueue;
        QueueFamilyIndex = queueFamilyIndex;
        Info = info;
    }

    /// <summary>Gets the graphics queue family selected for this device.</summary>
    public uint QueueFamilyIndex { get; }

    /// <summary>Gets the graphics queue retrieved from the owned logical device.</summary>
    /// <remarks>Internal until queue submission and synchronization contracts are implemented.</remarks>
    internal Queue GraphicsQueue { get; }

    /// <inheritdoc />
    public GpuDeviceInfo Info { get; }

    /// <summary>
    /// Creates a logical device for an adapter ID previously returned by
    /// <see cref="VulkanAdapterProvider.EnumerateAdaptersAsync"/>.
    /// </summary>
    public static ValueTask<VulkanGpuDevice> CreateAsync(
        string adapterId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adapterId);
        cancellationToken.ThrowIfCancellationRequested();

        Vk? vk = null;
        Instance instance = default;
        Device device = default;
        var instanceCreated = false;
        var deviceCreated = false;

        try
        {
            vk = Vk.GetApi();
            var applicationInfo = new ApplicationInfo
            {
                SType = StructureType.ApplicationInfo,
                ApiVersion = (1u << 22)
            };
            var instanceCreateInfo = new InstanceCreateInfo
            {
                SType = StructureType.InstanceCreateInfo,
                PApplicationInfo = &applicationInfo
            };

            var instanceResult = vk.CreateInstance(&instanceCreateInfo, null, out instance);
            if (instanceResult != Result.Success)
                throw new InvalidOperationException($"Vulkan instance creation failed: {instanceResult}.");
            instanceCreated = true;

            cancellationToken.ThrowIfCancellationRequested();

            uint physicalDeviceCount = 0;
            var countResult = vk.EnumeratePhysicalDevices(instance, &physicalDeviceCount, null);
            if (countResult != Result.Success)
                throw new InvalidOperationException($"Vulkan physical-device query failed: {countResult}.");
            if (physicalDeviceCount == 0)
                throw new InvalidOperationException("The Vulkan loader reported no physical devices.");

            var physicalDevices = stackalloc PhysicalDevice[checked((int)physicalDeviceCount)];
            var enumerateResult = vk.EnumeratePhysicalDevices(instance, &physicalDeviceCount, physicalDevices);
            if (enumerateResult != Result.Success && enumerateResult != Result.Incomplete)
                throw new InvalidOperationException($"Vulkan physical-device enumeration failed: {enumerateResult}.");

            PhysicalDevice selected = default;
            PhysicalDeviceProperties selectedProperties = default;
            uint selectedQueueFamily = 0;
            var found = false;

            for (var deviceIndex = 0; deviceIndex < physicalDeviceCount; deviceIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var candidate = physicalDevices[deviceIndex];
                vk.GetPhysicalDeviceProperties(candidate, out var properties);

                var candidateId = $"vulkan:{properties.VendorID:x4}:{properties.DeviceID:x4}:{deviceIndex}";
                if (!string.Equals(candidateId, adapterId, StringComparison.Ordinal))
                    continue;

                uint queueCount = 0;
                vk.GetPhysicalDeviceQueueFamilyProperties(candidate, &queueCount, null);
                if (queueCount == 0)
                    throw new InvalidOperationException($"Selected Vulkan adapter '{adapterId}' exposes no queue families.");

                var queues = stackalloc QueueFamilyProperties[checked((int)queueCount)];
                vk.GetPhysicalDeviceQueueFamilyProperties(candidate, &queueCount, queues);

                for (uint queueIndex = 0; queueIndex < queueCount; queueIndex++)
                {
                    if ((queues[queueIndex].QueueFlags & QueueFlags.GraphicsBit) == 0)
                        continue;

                    selected = candidate;
                    selectedProperties = properties;
                    selectedQueueFamily = queueIndex;
                    found = true;
                    break;
                }

                if (!found)
                    throw new NotSupportedException($"Selected Vulkan adapter '{adapterId}' has no graphics-capable queue family.");

                break;
            }

            if (!found)
                throw new ArgumentException(
                    $"Adapter ID '{adapterId}' was not returned by the current Vulkan adapter inventory.",
                    nameof(adapterId));

            cancellationToken.ThrowIfCancellationRequested();

            var queuePriority = 1.0f;
            var queueCreateInfo = new DeviceQueueCreateInfo
            {
                SType = StructureType.DeviceQueueCreateInfo,
                QueueFamilyIndex = selectedQueueFamily,
                QueueCount = 1,
                PQueuePriorities = &queuePriority
            };
            var deviceCreateInfo = new DeviceCreateInfo
            {
                SType = StructureType.DeviceCreateInfo,
                QueueCreateInfoCount = 1,
                PQueueCreateInfos = &queueCreateInfo
            };

            var deviceResult = vk.CreateDevice(selected, &deviceCreateInfo, null, out device);
            if (deviceResult != Result.Success)
                throw new InvalidOperationException($"Vulkan logical-device creation failed: {deviceResult}.");
            deviceCreated = true;

            // Vulkan queues are retrieved from the logical device after creation. Queue index zero
            // is valid because the matching queue-create info requested one queue from this family.
            vk.GetDeviceQueue(device, selectedQueueFamily, 0, out var graphicsQueue);

            var name = ReadDeviceName(&selectedProperties);
            var info = new GpuDeviceInfo(
                string.IsNullOrWhiteSpace(name) ? "Vulkan device" : name,
                "Vulkan",
                selectedProperties.VendorID,
                selectedProperties.DeviceID,
                IsSoftware: selectedProperties.DeviceType == PhysicalDeviceType.Cpu);

            var result = new VulkanGpuDevice(
                vk, instance, device, graphicsQueue, selectedQueueFamily, info);

            // Ownership has moved to the returned object.
            vk = null;
            instanceCreated = false;
            deviceCreated = false;
            return ValueTask.FromResult(result);
        }
        finally
        {
            if (deviceCreated && vk is not null)
                vk.DestroyDevice(device, null);
            if (instanceCreated && vk is not null)
                vk.DestroyInstance(instance, null);
            vk?.Dispose();
        }
    }

    /// <inheritdoc />
    public ValueTask<IGpuBuffer> CreateBufferAsync(
        GpuBufferDescriptor descriptor,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        descriptor.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        throw new NotSupportedException(
            "Vulkan buffer allocation is the next implementation slice; this device currently proves logical-device creation only.");
    }

    /// <inheritdoc />
    public ValueTask UploadAsync(
        IGpuBuffer destination,
        ReadOnlyMemory<byte> source,
        ulong destinationOffset = 0,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(destination);
        cancellationToken.ThrowIfCancellationRequested();
        throw new NotSupportedException(
            "Vulkan buffer upload is not implemented until native buffer allocation and synchronization are available.");
    }

    /// <inheritdoc />
    public ValueTask<byte[]> ReadbackAsync(
        IGpuBuffer source,
        ulong sizeInBytes,
        ulong sourceOffset = 0,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(source);
        source.Descriptor.ValidateReadbackRange(sourceOffset, sizeInBytes);
        if (source.IsDisposed)
            throw new ObjectDisposedException(nameof(source));
        cancellationToken.ThrowIfCancellationRequested();
        throw new NotSupportedException(
            "Vulkan buffer readback is not implemented until native allocation, transfer submission, and synchronization are available.");
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        if (_disposed)
            return ValueTask.CompletedTask;

        var idleResult = _vk.DeviceWaitIdle(_device);
        _vk.DestroyDevice(_device, null);
        _vk.DestroyInstance(_instance, null);
        _vk.Dispose();
        _disposed = true;

        if (idleResult != Result.Success)
            throw new InvalidOperationException($"Vulkan device idle wait failed during disposal: {idleResult}.");

        return ValueTask.CompletedTask;
    }

    private static string ReadDeviceName(PhysicalDeviceProperties* properties)
    {
        byte* name = properties->DeviceName;
        return Marshal.PtrToStringAnsi((nint)name) ?? string.Empty;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
