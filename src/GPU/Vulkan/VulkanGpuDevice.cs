using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.Vulkan;
using VulkanBuffer = Silk.NET.Vulkan.Buffer;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>Creates and owns a Vulkan logical device, buffers, and serialized transfer submissions.</summary>
/// <remarks>
/// Upload and readback use host-visible staging allocations. Queue work is fence-completed before
/// staging resources are reclaimed or cancellation is reported. This first implementation
/// intentionally serializes operations; asynchronous multi-queue scheduling is a later layer.
/// </remarks>
public sealed unsafe partial class VulkanGpuDevice : IGpuDevice
{
    private readonly object _sync = new();
    private readonly HashSet<VulkanGpuBuffer> _buffers = [];
    private readonly HashSet<VulkanOffscreenImage> _images = [];
    private readonly Vk _vk;
    private readonly Instance _instance;
    private readonly PhysicalDevice _physicalDevice;
    private readonly Device _device;
    private readonly Queue _graphicsQueue;
    private readonly object _queueSynchronization;
    private readonly CommandPool _commandPool;
    private readonly bool _ownsVulkanApi;
    private readonly bool _ownsInstance;
    private readonly bool _ownsDevice;
    private volatile bool _disposed;

    private VulkanGpuDevice(
        Vk vk,
        Instance instance,
        PhysicalDevice physicalDevice,
        Device device,
        Queue graphicsQueue,
        object queueSynchronization,
        CommandPool commandPool,
        uint queueFamilyIndex,
        QueueFlags selectedQueueCapabilities,
        GpuDeviceInfo info,
        bool ownsVulkanApi,
        bool ownsInstance,
        bool ownsDevice)
    {
        _vk = vk;
        _instance = instance;
        _physicalDevice = physicalDevice;
        _device = device;
        _graphicsQueue = graphicsQueue;
        _queueSynchronization = queueSynchronization;
        _commandPool = commandPool;
        _ownsVulkanApi = ownsVulkanApi;
        _ownsInstance = ownsInstance;
        _ownsDevice = ownsDevice;
        QueueFamilyIndex = queueFamilyIndex;
        SelectedQueueCapabilities = selectedQueueCapabilities;
        Info = info;
    }

    /// <summary>Gets the queue family selected for this device.</summary>
    public uint QueueFamilyIndex { get; }

    /// <summary>Gets the Vulkan capabilities exposed by the selected queue family.</summary>
    public QueueFlags SelectedQueueCapabilities { get; }

    /// <summary>Indicates whether the selected queue family supports compute dispatch.</summary>
    public bool SupportsCompute => (SelectedQueueCapabilities & QueueFlags.ComputeBit) != 0;

    /// <inheritdoc />
    public GpuDeviceInfo Info { get; }

    /// <summary>
    /// Queries the selected physical device and chooses a color format suitable for an offscreen
    /// render target that will be copied back to host memory.
    /// </summary>
    public Format SelectOffscreenColorFormat()
    {
        lock (_sync)
        {
            ThrowIfDisposed();

            var candidates = new[]
            {
                Format.R8G8B8A8Unorm,
                Format.B8G8R8A8Unorm
            };
            var support = new List<VulkanOffscreenColorFormatSupport>(candidates.Length);

            foreach (var format in candidates)
            {
                _vk.GetPhysicalDeviceFormatProperties(_physicalDevice, format, out var properties);
                support.Add(new VulkanOffscreenColorFormatSupport(
                    format,
                    properties.OptimalTilingFeatures));
            }

            return VulkanOffscreenColorFormatSelector.Select(support);
        }
    }

    /// <summary>Queries a portable depth/stencil attachment format supported by the selected physical device.</summary>
    public Format SelectOffscreenDepthFormat()
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            var candidates = new[]
            {
                Format.D32Sfloat,
                Format.D16Unorm
            };
            var support = new List<VulkanOffscreenDepthFormatSupport>(candidates.Length);
            foreach (var format in candidates)
            {
                _vk.GetPhysicalDeviceFormatProperties(_physicalDevice, format, out var properties);
                support.Add(new VulkanOffscreenDepthFormatSupport(format, properties.OptimalTilingFeatures));
            }
            return VulkanOffscreenDepthFormatSelector.Select(support);
        }
    }

    /// <summary>Creates a device-local offscreen color image, depth attachment, and their image views.</summary>
    /// <remarks>The image starts in <see cref="ImageLayout.Undefined"/>; rendering and transitions are separate steps.</remarks>
    public ValueTask<VulkanOffscreenImage> CreateOffscreenColorImageAsync(
        uint width,
        uint height,
        CancellationToken cancellationToken = default)
    {
        if (width == 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Image width must be greater than zero.");
        if (height == 0)
            throw new ArgumentOutOfRangeException(nameof(height), "Image height must be greater than zero.");

        lock (_sync)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            var format = SelectOffscreenColorFormat();
            var depthFormat = SelectOffscreenDepthFormat();
            Image image = default;
            DeviceMemory memory = default;
            ImageView view = default;
            Image depthImage = default;
            DeviceMemory depthMemory = default;
            ImageView depthView = default;
            ulong depthAllocationSize = 0;
            var imageCreated = false;
            var memoryAllocated = false;
            var viewCreated = false;
            var depthImageCreated = false;
            var depthMemoryAllocated = false;
            var depthViewCreated = false;

            try
            {
                var imageInfo = new ImageCreateInfo
                {
                    SType = StructureType.ImageCreateInfo,
                    ImageType = ImageType.Type2D,
                    Format = format,
                    Extent = new Extent3D(width, height, 1),
                    MipLevels = 1,
                    ArrayLayers = 1,
                    Samples = SampleCountFlags.Count1Bit,
                    Tiling = ImageTiling.Optimal,
                    Usage = ImageUsageFlags.ColorAttachmentBit | ImageUsageFlags.TransferDstBit | ImageUsageFlags.TransferSrcBit,
                    SharingMode = SharingMode.Exclusive,
                    InitialLayout = ImageLayout.Undefined
                };
                var createResult = _vk.CreateImage(_device, &imageInfo, null, out image);
                if (createResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen image creation failed: {createResult}.");
                imageCreated = true;

                cancellationToken.ThrowIfCancellationRequested();
                _vk.GetImageMemoryRequirements(_device, image, out var requirements);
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
                    throw new InvalidOperationException($"Vulkan offscreen image memory allocation failed: {allocationResult}.");
                memoryAllocated = true;

                cancellationToken.ThrowIfCancellationRequested();
                var bindResult = _vk.BindImageMemory(_device, image, memory, 0);
                if (bindResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen image memory binding failed: {bindResult}.");

                var viewInfo = new ImageViewCreateInfo
                {
                    SType = StructureType.ImageViewCreateInfo,
                    Image = image,
                    ViewType = ImageViewType.Type2D,
                    Format = format,
                    Components = new ComponentMapping(
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity),
                    SubresourceRange = new ImageSubresourceRange(
                        ImageAspectFlags.ColorBit, 0, 1, 0, 1)
                };
                var viewResult = _vk.CreateImageView(_device, &viewInfo, null, out view);
                if (viewResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen image-view creation failed: {viewResult}.");
                viewCreated = true;

                cancellationToken.ThrowIfCancellationRequested();
                var depthImageInfo = new ImageCreateInfo
                {
                    SType = StructureType.ImageCreateInfo,
                    ImageType = ImageType.Type2D,
                    Format = depthFormat,
                    Extent = new Extent3D(width, height, 1),
                    MipLevels = 1,
                    ArrayLayers = 1,
                    Samples = SampleCountFlags.Count1Bit,
                    Tiling = ImageTiling.Optimal,
                    Usage = ImageUsageFlags.DepthStencilAttachmentBit,
                    SharingMode = SharingMode.Exclusive,
                    InitialLayout = ImageLayout.Undefined
                };
                var depthCreateResult = _vk.CreateImage(_device, &depthImageInfo, null, out depthImage);
                if (depthCreateResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen depth-image creation failed: {depthCreateResult}.");
                depthImageCreated = true;

                _vk.GetImageMemoryRequirements(_device, depthImage, out var depthRequirements);
                depthAllocationSize = depthRequirements.Size;
                _vk.GetPhysicalDeviceMemoryProperties(_physicalDevice, out var depthMemoryProperties);
                var depthMemoryTypeIndex = VulkanMemoryTypeSelector.Find(
                    depthMemoryProperties,
                    depthRequirements.MemoryTypeBits,
                    MemoryPropertyFlags.DeviceLocalBit);
                var depthAllocationInfo = new MemoryAllocateInfo
                {
                    SType = StructureType.MemoryAllocateInfo,
                    AllocationSize = depthRequirements.Size,
                    MemoryTypeIndex = depthMemoryTypeIndex
                };
                var depthAllocationResult = _vk.AllocateMemory(_device, &depthAllocationInfo, null, out depthMemory);
                if (depthAllocationResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen depth-image memory allocation failed: {depthAllocationResult}.");
                depthMemoryAllocated = true;

                var depthBindResult = _vk.BindImageMemory(_device, depthImage, depthMemory, 0);
                if (depthBindResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen depth-image memory binding failed: {depthBindResult}.");

                var depthViewInfo = new ImageViewCreateInfo
                {
                    SType = StructureType.ImageViewCreateInfo,
                    Image = depthImage,
                    ViewType = ImageViewType.Type2D,
                    Format = depthFormat,
                    Components = new ComponentMapping(
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity,
                        ComponentSwizzle.Identity),
                    SubresourceRange = new ImageSubresourceRange(ImageAspectFlags.DepthBit, 0, 1, 0, 1)
                };
                var depthViewResult = _vk.CreateImageView(_device, &depthViewInfo, null, out depthView);
                if (depthViewResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen depth-image view creation failed: {depthViewResult}.");
                depthViewCreated = true;

                cancellationToken.ThrowIfCancellationRequested();
                var result = new VulkanOffscreenImage(
                    this, image, memory, view, width, height, format, requirements.Size,
                    depthImage, depthMemory, depthView, depthFormat, depthAllocationSize);
                _images.Add(result);
                return ValueTask.FromResult(result);
            }
            catch
            {
                if (depthViewCreated)
                    _vk.DestroyImageView(_device, depthView, null);
                if (depthImageCreated)
                    _vk.DestroyImage(_device, depthImage, null);
                if (depthMemoryAllocated)
                    _vk.FreeMemory(_device, depthMemory, null);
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

    /// <summary>Creates a logical device for an adapter ID returned by the Vulkan adapter inventory.</summary>
    public static ValueTask<VulkanGpuDevice> CreateAsync(
        string adapterId,
        CancellationToken cancellationToken = default) =>
        CreateAsync(adapterId, QueueFlags.GraphicsBit, cancellationToken);

    /// <summary>Creates a device whose selected queue family supports both graphics and compute.</summary>
    /// <remarks>This is the required entry point for same-queue compute-to-render workloads.</remarks>
    public static ValueTask<VulkanGpuDevice> CreateGraphicsComputeAsync(
        string adapterId,
        CancellationToken cancellationToken = default) =>
        CreateAsync(adapterId, QueueFlags.GraphicsBit | QueueFlags.ComputeBit, cancellationToken);

    /// <summary>Creates a Visualize device wrapper over a host-owned Vulkan context.</summary>
    /// <remarks>
    /// The supplied instance, physical device, logical device, queue, and dispatch object remain
    /// host-owned. Visualize creates and owns only its command pool and child resources. The host
    /// must keep the context alive until this wrapper and all its resources have been disposed.
    /// </remarks>
    public static ValueTask<VulkanGpuDevice> CreateBorrowedAsync(
        VulkanBorrowedDeviceContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Validate();
        cancellationToken.ThrowIfCancellationRequested();

        var vk = context.Api;
        uint queueFamilyCount = 0;
        vk.GetPhysicalDeviceQueueFamilyProperties(context.PhysicalDevice, &queueFamilyCount, null);
        if (queueFamilyCount == 0 || context.QueueFamilyIndex >= queueFamilyCount)
            throw new ArgumentOutOfRangeException(nameof(context), "The borrowed queue-family index is not exposed by the physical device.");

        var queueFamilies = stackalloc QueueFamilyProperties[checked((int)queueFamilyCount)];
        vk.GetPhysicalDeviceQueueFamilyProperties(context.PhysicalDevice, &queueFamilyCount, queueFamilies);
        var selectedCapabilities = queueFamilies[checked((int)context.QueueFamilyIndex)].QueueFlags;
        if ((selectedCapabilities & QueueFlags.GraphicsBit) == 0)
            throw new NotSupportedException("The borrowed Vulkan queue family does not support graphics commands.");

        vk.GetDeviceQueue(context.Device, context.QueueFamilyIndex, context.QueueIndex, out var expectedQueue);
        if (expectedQueue.Handle != context.GraphicsQueue.Handle)
            throw new ArgumentException("The supplied queue handle does not match the device queue at the declared family and index.", nameof(context));

        vk.GetPhysicalDeviceProperties(context.PhysicalDevice, out var properties);
        var name = ReadDeviceName(&properties);
        var info = new GpuDeviceInfo(
            string.IsNullOrWhiteSpace(name) ? "Borrowed Vulkan device" : name,
            "Vulkan",
            properties.VendorID,
            properties.DeviceID,
            IsSoftware: properties.DeviceType == PhysicalDeviceType.Cpu);

        CommandPool commandPool = default;
        var commandPoolCreated = false;
        try
        {
            var poolInfo = new CommandPoolCreateInfo
            {
                SType = StructureType.CommandPoolCreateInfo,
                Flags = CommandPoolCreateFlags.ResetCommandBufferBit,
                QueueFamilyIndex = context.QueueFamilyIndex
            };
            var result = vk.CreateCommandPool(context.Device, &poolInfo, null, out commandPool);
            if (result != Result.Success)
                throw new InvalidOperationException($"Borrowed Vulkan command-pool creation failed: {result}.");
            commandPoolCreated = true;
            cancellationToken.ThrowIfCancellationRequested();

            var device = new VulkanGpuDevice(
                vk, context.Instance, context.PhysicalDevice, context.Device,
                context.GraphicsQueue, context.QueueSynchronization, commandPool, context.QueueFamilyIndex,
                selectedCapabilities, info, ownsVulkanApi: false,
                ownsInstance: false, ownsDevice: false);
            commandPoolCreated = false;
            return ValueTask.FromResult(device);
        }
        finally
        {
            if (commandPoolCreated)
                vk.DestroyCommandPool(context.Device, commandPool, null);
        }
    }

    private static ValueTask<VulkanGpuDevice> CreateAsync(
        string adapterId,
        QueueFlags requiredQueueCapabilities,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adapterId);
        if (requiredQueueCapabilities == 0)
            throw new ArgumentOutOfRangeException(nameof(requiredQueueCapabilities));
        cancellationToken.ThrowIfCancellationRequested();

        Vk? vk = null;
        Instance instance = default;
        Device device = default;
        CommandPool commandPool = default;
        var instanceCreated = false;
        var deviceCreated = false;
        var commandPoolCreated = false;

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
            QueueFlags selectedQueueCapabilities = 0;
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

                var queueCapabilities = new QueueFlags[checked((int)queueCount)];
                for (var queueIndex = 0; queueIndex < queueCount; queueIndex++)
                    queueCapabilities[checked((int)queueIndex)] = queues[queueIndex].QueueFlags;

                selectedQueueFamily = VulkanQueueFamilySelector.Select(queueCapabilities, requiredQueueCapabilities);
                selectedQueueCapabilities = queueCapabilities[checked((int)selectedQueueFamily)];
                selected = candidate;
                selectedProperties = properties;
                found = true;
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

            vk.GetDeviceQueue(device, selectedQueueFamily, 0, out var graphicsQueue);

            var poolCreateInfo = new CommandPoolCreateInfo
            {
                SType = StructureType.CommandPoolCreateInfo,
                Flags = CommandPoolCreateFlags.ResetCommandBufferBit,
                QueueFamilyIndex = selectedQueueFamily
            };
            var poolResult = vk.CreateCommandPool(device, &poolCreateInfo, null, out commandPool);
            if (poolResult != Result.Success)
                throw new InvalidOperationException($"Vulkan transfer command-pool creation failed: {poolResult}.");
            commandPoolCreated = true;

            var name = ReadDeviceName(&selectedProperties);
            var info = new GpuDeviceInfo(
                string.IsNullOrWhiteSpace(name) ? "Vulkan device" : name,
                "Vulkan",
                selectedProperties.VendorID,
                selectedProperties.DeviceID,
                IsSoftware: selectedProperties.DeviceType == PhysicalDeviceType.Cpu);

            var result = new VulkanGpuDevice(
                vk, instance, selected, device, graphicsQueue, new object(), commandPool,
                selectedQueueFamily, selectedQueueCapabilities, info,
                ownsVulkanApi: true, ownsInstance: true, ownsDevice: true);

            vk = null;
            instanceCreated = false;
            deviceCreated = false;
            commandPoolCreated = false;
            return ValueTask.FromResult(result);
        }
        finally
        {
            if (commandPoolCreated && vk is not null)
                vk.DestroyCommandPool(device, commandPool, null);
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
        lock (_sync)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult<IGpuBuffer>(
                AllocateBuffer(descriptor, 0, MemoryPropertyFlags.DeviceLocalBit, cancellationToken));
        }
    }

    private VulkanGpuBuffer AllocateBuffer(
        GpuBufferDescriptor descriptor,
        MemoryPropertyFlags requiredProperties,
        MemoryPropertyFlags preferredProperties,
        CancellationToken cancellationToken)
    {
        descriptor.Validate();
        cancellationToken.ThrowIfCancellationRequested();

        VulkanBuffer buffer = default;
        DeviceMemory memory = default;
        var bufferCreated = false;

        try
        {
            var bufferCreateInfo = new BufferCreateInfo
            {
                SType = StructureType.BufferCreateInfo,
                Size = descriptor.SizeInBytes,
                Usage = VulkanBufferUsageMapper.Map(descriptor.Usage),
                SharingMode = SharingMode.Exclusive
            };

            var createResult = _vk.CreateBuffer(_device, &bufferCreateInfo, null, out buffer);
            if (createResult != Result.Success)
                throw new InvalidOperationException($"Vulkan buffer creation failed: {createResult}.");
            bufferCreated = true;

            cancellationToken.ThrowIfCancellationRequested();

            _vk.GetBufferMemoryRequirements(_device, buffer, out var requirements);
            _vk.GetPhysicalDeviceMemoryProperties(_physicalDevice, out var memoryProperties);
            var memoryTypeIndex = VulkanMemoryTypeSelector.Find(
                memoryProperties,
                requirements.MemoryTypeBits,
                requiredProperties,
                preferredProperties);
            var selectedProperties = memoryProperties.MemoryTypes[checked((int)memoryTypeIndex)].PropertyFlags;

            var allocationInfo = new MemoryAllocateInfo
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = requirements.Size,
                MemoryTypeIndex = memoryTypeIndex
            };

            var allocationResult = _vk.AllocateMemory(_device, &allocationInfo, null, out memory);
            if (allocationResult != Result.Success)
                throw new InvalidOperationException($"Vulkan buffer memory allocation failed: {allocationResult}.");

            cancellationToken.ThrowIfCancellationRequested();

            var bindResult = _vk.BindBufferMemory(_device, buffer, memory, 0);
            if (bindResult != Result.Success)
                throw new InvalidOperationException($"Vulkan buffer memory binding failed: {bindResult}.");

            var result = new VulkanGpuBuffer(
                this, buffer, memory, descriptor, selectedProperties, requirements.Size);
            _buffers.Add(result);
            return result;
        }
        catch
        {
            if (bufferCreated)
                _vk.DestroyBuffer(_device, buffer, null);
            if (memory.Handle != 0)
                _vk.FreeMemory(_device, memory, null);
            throw;
        }
    }

    /// <inheritdoc />
    public ValueTask UploadAsync(
        IGpuBuffer destination,
        ReadOnlyMemory<byte> source,
        ulong destinationOffset = 0,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(destination);
            var target = GetOwnedBuffer(destination);
            target.Descriptor.ValidateUploadRange(destinationOffset, checked((ulong)source.Length));
            if ((target.Descriptor.Usage & GpuBufferUsage.TransferDestination) == 0)
                throw new InvalidOperationException("Vulkan upload requires the destination buffer to declare TransferDestination usage.");
            cancellationToken.ThrowIfCancellationRequested();
            if (source.IsEmpty)
                return ValueTask.CompletedTask;

            var staging = AllocateBuffer(
                new GpuBufferDescriptor(
                    checked((ulong)source.Length),
                    GpuBufferUsage.TransferSource,
                    "Vulkan upload staging"),
                MemoryPropertyFlags.HostVisibleBit,
                MemoryPropertyFlags.HostCoherentBit,
                cancellationToken);

            try
            {
                void* mapped = null;
                var mapResult = _vk.MapMemory(_device, staging.NativeMemory, 0, staging.AllocationSize, 0, &mapped);
                if (mapResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan staging memory map failed: {mapResult}.");

                try
                {
                    source.Span.CopyTo(new Span<byte>(mapped, source.Length));
                    if ((staging.MemoryProperties & MemoryPropertyFlags.HostCoherentBit) == 0)
                        FlushMappedMemory(staging);
                }
                finally
                {
                    _vk.UnmapMemory(_device, staging.NativeMemory);
                }

                cancellationToken.ThrowIfCancellationRequested();
                SubmitBufferCopy(staging, target, 0, destinationOffset, checked((ulong)source.Length),
                    prepareSourceForTransfer: false, publishDestination: true);
                cancellationToken.ThrowIfCancellationRequested();
                return ValueTask.CompletedTask;
            }
            finally
            {
                ReleaseBuffer(staging);
            }
        }
    }

    /// <inheritdoc />
    public ValueTask<byte[]> ReadbackAsync(
        IGpuBuffer source,
        ulong sizeInBytes,
        ulong sourceOffset = 0,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(source);
            var sourceBuffer = GetOwnedBuffer(source);
            sourceBuffer.Descriptor.ValidateReadbackRange(sourceOffset, sizeInBytes);
            cancellationToken.ThrowIfCancellationRequested();

            if (sizeInBytes == 0)
                return ValueTask.FromResult(Array.Empty<byte>());

            var staging = AllocateBuffer(
                new GpuBufferDescriptor(sizeInBytes, GpuBufferUsage.TransferDestination, "Vulkan readback staging"),
                MemoryPropertyFlags.HostVisibleBit,
                MemoryPropertyFlags.HostCoherentBit,
                cancellationToken);

            try
            {
                SubmitBufferCopy(sourceBuffer, staging, sourceOffset, 0, sizeInBytes,
                    prepareSourceForTransfer: true, publishDestination: false);

                cancellationToken.ThrowIfCancellationRequested();

                void* mapped = null;
                var mapResult = _vk.MapMemory(_device, staging.NativeMemory, 0, staging.AllocationSize, 0, &mapped);
                if (mapResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan readback memory map failed: {mapResult}.");

                try
                {
                    if ((staging.MemoryProperties & MemoryPropertyFlags.HostCoherentBit) == 0)
                        InvalidateMappedMemory(staging);

                    var result = new byte[checked((int)sizeInBytes)];
                    new ReadOnlySpan<byte>(mapped, result.Length).CopyTo(result);
                    cancellationToken.ThrowIfCancellationRequested();
                    return ValueTask.FromResult(result);
                }
                finally
                {
                    _vk.UnmapMemory(_device, staging.NativeMemory);
                }
            }
            finally
            {
                ReleaseBuffer(staging);
            }
        }
    }

    private VulkanGpuBuffer GetOwnedBuffer(IGpuBuffer buffer)
    {
        if (buffer is not VulkanGpuBuffer vulkanBuffer || !ReferenceEquals(vulkanBuffer.Owner, this))
            throw new ArgumentException("The buffer was not created by this Vulkan device.", nameof(buffer));
        if (vulkanBuffer.IsDisposed)
            throw new ObjectDisposedException(nameof(buffer));
        return vulkanBuffer;
    }

    private void SubmitBufferCopy(
        VulkanGpuBuffer source,
        VulkanGpuBuffer destination,
        ulong sourceOffset,
        ulong destinationOffset,
        ulong size,
        bool prepareSourceForTransfer,
        bool publishDestination)
    {
        CommandBuffer commandBuffer = default;
        Fence fence = default;
        var commandAllocated = false;
        var submitted = false;
        var completed = false;

        try
        {
            var allocateInfo = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = _commandPool,
                Level = CommandBufferLevel.Primary,
                CommandBufferCount = 1
            };
            var allocateResult = _vk.AllocateCommandBuffers(_device, &allocateInfo, &commandBuffer);
            if (allocateResult != Result.Success)
                throw new InvalidOperationException($"Vulkan command-buffer allocation failed: {allocateResult}.");
            commandAllocated = true;

            var beginInfo = new CommandBufferBeginInfo
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };
            var beginResult = _vk.BeginCommandBuffer(commandBuffer, &beginInfo);
            if (beginResult != Result.Success)
                throw new InvalidOperationException($"Vulkan command-buffer begin failed: {beginResult}.");

            if (prepareSourceForTransfer)
            {
                var sourceBarrier = new BufferMemoryBarrier
                {
                    SType = StructureType.BufferMemoryBarrier,
                    SrcAccessMask = AccessFlags.MemoryWriteBit,
                    DstAccessMask = AccessFlags.TransferReadBit,
                    SrcQueueFamilyIndex = uint.MaxValue,
                    DstQueueFamilyIndex = uint.MaxValue,
                    Buffer = source.NativeBuffer,
                    Offset = sourceOffset,
                    Size = size
                };
                _vk.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.AllCommandsBit,
                    PipelineStageFlags.TransferBit,
                    0,
                    0, null,
                    1, &sourceBarrier,
                    0, null);
            }

            var copy = new BufferCopy
            {
                SrcOffset = sourceOffset,
                DstOffset = destinationOffset,
                Size = size
            };
            _vk.CmdCopyBuffer(commandBuffer, source.NativeBuffer, destination.NativeBuffer, 1, &copy);

            if (publishDestination)
            {
                var destinationBarrier = new BufferMemoryBarrier
                {
                    SType = StructureType.BufferMemoryBarrier,
                    SrcAccessMask = AccessFlags.TransferWriteBit,
                    DstAccessMask = AccessFlags.MemoryReadBit | AccessFlags.MemoryWriteBit,
                    SrcQueueFamilyIndex = uint.MaxValue,
                    DstQueueFamilyIndex = uint.MaxValue,
                    Buffer = destination.NativeBuffer,
                    Offset = destinationOffset,
                    Size = size
                };
                _vk.CmdPipelineBarrier(
                    commandBuffer,
                    PipelineStageFlags.TransferBit,
                    PipelineStageFlags.AllCommandsBit,
                    0,
                    0, null,
                    1, &destinationBarrier,
                    0, null);
            }

            var endResult = _vk.EndCommandBuffer(commandBuffer);
            if (endResult != Result.Success)
                throw new InvalidOperationException($"Vulkan command-buffer end failed: {endResult}.");

            var fenceInfo = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
            var fenceResult = _vk.CreateFence(_device, &fenceInfo, null, out fence);
            if (fenceResult != Result.Success)
                throw new InvalidOperationException($"Vulkan transfer fence creation failed: {fenceResult}.");

            var submitInfo = new SubmitInfo
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &commandBuffer
            };
            var submitResult = SubmitQueue(1, &submitInfo, fence);
            if (submitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan transfer queue submission failed: {submitResult}.");
            submitted = true;

            // Once submitted, do not reclaim command/staging resources until the fence completes.
            var waitResult = _vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue);
            if (waitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan transfer fence wait failed: {waitResult}.");
            completed = true;
        }
        finally
        {
            if (submitted && !completed)
                BestEffortWaitForDeviceIdle();

            if (fence.Handle != 0)
                _vk.DestroyFence(_device, fence, null);
            if (commandAllocated)
                _vk.FreeCommandBuffers(_device, _commandPool, 1, &commandBuffer);
        }
    }

    private void FlushMappedMemory(VulkanGpuBuffer buffer)
    {
        var range = new MappedMemoryRange
        {
            SType = StructureType.MappedMemoryRange,
            Memory = buffer.NativeMemory,
            Offset = 0,
            Size = ulong.MaxValue
        };
        var result = _vk.FlushMappedMemoryRanges(_device, 1, &range);
        if (result != Result.Success)
            throw new InvalidOperationException($"Vulkan staging memory flush failed: {result}.");
    }

    private void InvalidateMappedMemory(VulkanGpuBuffer buffer)
    {
        var range = new MappedMemoryRange
        {
            SType = StructureType.MappedMemoryRange,
            Memory = buffer.NativeMemory,
            Offset = 0,
            Size = ulong.MaxValue
        };
        var result = _vk.InvalidateMappedMemoryRanges(_device, 1, &range);
        if (result != Result.Success)
            throw new InvalidOperationException($"Vulkan readback memory invalidation failed: {result}.");
    }

    private void ReleaseBuffer(VulkanGpuBuffer buffer)
    {
        if (buffer.IsDisposed)
            return;
        buffer.DestroyNative(_vk, _device);
        _buffers.Remove(buffer);
    }

    /// <summary>Transitions an owned offscreen image between the supported graphics/readback layouts.</summary>
    public ValueTask TransitionOffscreenImageLayoutAsync(
        VulkanOffscreenImage image,
        ImageLayout newLayout,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(image);
            if (!ReferenceEquals(image.Owner, this) || image.IsDisposed)
                throw new ArgumentException("The image is not a live resource owned by this Vulkan device.", nameof(image));
            cancellationToken.ThrowIfCancellationRequested();

            var oldLayout = image.CurrentLayout;
            if (oldLayout == newLayout)
                return ValueTask.CompletedTask;

            var (sourceStage, destinationStage, sourceAccess, destinationAccess) =
                (oldLayout, newLayout) switch
                {
                    (ImageLayout.Undefined, ImageLayout.ColorAttachmentOptimal) =>
                        (PipelineStageFlags.TopOfPipeBit, PipelineStageFlags.ColorAttachmentOutputBit,
                            (AccessFlags)0, AccessFlags.ColorAttachmentReadBit | AccessFlags.ColorAttachmentWriteBit),
                    (ImageLayout.Undefined, ImageLayout.TransferDstOptimal) =>
                        (PipelineStageFlags.TopOfPipeBit, PipelineStageFlags.TransferBit,
                            (AccessFlags)0, AccessFlags.TransferWriteBit),
                    (ImageLayout.ColorAttachmentOptimal, ImageLayout.TransferDstOptimal) =>
                        (PipelineStageFlags.ColorAttachmentOutputBit, PipelineStageFlags.TransferBit,
                            AccessFlags.ColorAttachmentWriteBit, AccessFlags.TransferWriteBit),
                    (ImageLayout.TransferDstOptimal, ImageLayout.TransferSrcOptimal) =>
                        (PipelineStageFlags.TransferBit, PipelineStageFlags.TransferBit,
                            AccessFlags.TransferWriteBit, AccessFlags.TransferReadBit),
                    (ImageLayout.TransferSrcOptimal, ImageLayout.TransferDstOptimal) =>
                        (PipelineStageFlags.TransferBit, PipelineStageFlags.TransferBit,
                            AccessFlags.TransferReadBit, AccessFlags.TransferWriteBit),
                    (ImageLayout.ColorAttachmentOptimal, ImageLayout.TransferSrcOptimal) =>
                        (PipelineStageFlags.ColorAttachmentOutputBit, PipelineStageFlags.TransferBit,
                            AccessFlags.ColorAttachmentWriteBit, AccessFlags.TransferReadBit),
                    (ImageLayout.TransferSrcOptimal, ImageLayout.ColorAttachmentOptimal) =>
                        (PipelineStageFlags.TransferBit, PipelineStageFlags.ColorAttachmentOutputBit,
                            AccessFlags.TransferReadBit, AccessFlags.ColorAttachmentReadBit | AccessFlags.ColorAttachmentWriteBit),
                    _ => throw new NotSupportedException(
                        $"The Vulkan offscreen image transition {oldLayout} → {newLayout} is not supported.")
                };

            SubmitImageTransition(image, oldLayout, newLayout,
                sourceStage, destinationStage, sourceAccess, destinationAccess);
            image.SetCurrentLayout(newLayout);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Clears an owned offscreen image using the transfer engine after it has entered transfer-destination layout.</summary>
    public ValueTask ClearOffscreenImageAsync(
        VulkanOffscreenImage image,
        Vector4 color,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(image);
            if (!ReferenceEquals(image.Owner, this) || image.IsDisposed)
                throw new ArgumentException("The image is not a live resource owned by this Vulkan device.", nameof(image));
            if (image.CurrentLayout != ImageLayout.TransferDstOptimal)
                throw new InvalidOperationException("The offscreen image must be in TransferDstOptimal before it can be cleared.");
            if (!float.IsFinite(color.X) || !float.IsFinite(color.Y) ||
                !float.IsFinite(color.Z) || !float.IsFinite(color.W))
                throw new ArgumentOutOfRangeException(nameof(color), "Clear color components must be finite.");
            cancellationToken.ThrowIfCancellationRequested();

            SubmitImageClear(image, color);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Copies a transfer-source offscreen image into a tightly packed RGBA/BGRA byte array.</summary>
    public ValueTask<byte[]> ReadbackOffscreenImageAsync(
        VulkanOffscreenImage image,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(image);
            if (!ReferenceEquals(image.Owner, this) || image.IsDisposed)
                throw new ArgumentException("The image is not a live resource owned by this Vulkan device.", nameof(image));
            if (image.CurrentLayout != ImageLayout.TransferSrcOptimal)
                throw new InvalidOperationException("The offscreen image must be in TransferSrcOptimal before readback.");
            cancellationToken.ThrowIfCancellationRequested();

            var byteCount = checked((ulong)image.Width * image.Height * 4UL);
            if (byteCount > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(image), "Offscreen image readback exceeds the maximum managed byte-array length.");
            var staging = AllocateBuffer(
                new GpuBufferDescriptor(byteCount, GpuBufferUsage.TransferDestination, "Vulkan image readback staging"),
                MemoryPropertyFlags.HostVisibleBit,
                MemoryPropertyFlags.HostCoherentBit,
                cancellationToken);
            try
            {
                SubmitImageReadback(image, staging);

                void* mapped = null;
                var mapResult = _vk.MapMemory(_device, staging.NativeMemory, 0, staging.AllocationSize, 0, &mapped);
                if (mapResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan image readback memory map failed: {mapResult}.");

                try
                {
                    if ((staging.MemoryProperties & MemoryPropertyFlags.HostCoherentBit) == 0)
                        InvalidateMappedMemory(staging);
                    var result = new byte[checked((int)byteCount)];
                    new ReadOnlySpan<byte>(mapped, result.Length).CopyTo(result);
                    return ValueTask.FromResult(result);
                }
                finally
                {
                    _vk.UnmapMemory(_device, staging.NativeMemory);
                }
            }
            finally
            {
                ReleaseBuffer(staging);
            }
        }
    }

    private void SubmitImageClear(VulkanOffscreenImage image, Vector4 color)
    {
        CommandBuffer commandBuffer = default;
        Fence fence = default;
        var commandAllocated = false;
        var submitted = false;
        var completed = false;
        try
        {
            var allocateInfo = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = _commandPool,
                Level = CommandBufferLevel.Primary,
                CommandBufferCount = 1
            };
            var allocateResult = _vk.AllocateCommandBuffers(_device, &allocateInfo, &commandBuffer);
            if (allocateResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-clear command-buffer allocation failed: {allocateResult}.");
            commandAllocated = true;

            var beginInfo = new CommandBufferBeginInfo
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };
            var beginResult = _vk.BeginCommandBuffer(commandBuffer, &beginInfo);
            if (beginResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-clear command-buffer begin failed: {beginResult}.");

            var clear = default(ClearColorValue);
            ((float*)&clear)[0] = color.X;
            ((float*)&clear)[1] = color.Y;
            ((float*)&clear)[2] = color.Z;
            ((float*)&clear)[3] = color.W;
            var range = new ImageSubresourceRange
            {
                AspectMask = ImageAspectFlags.ColorBit,
                BaseMipLevel = 0,
                LevelCount = 1,
                BaseArrayLayer = 0,
                LayerCount = 1
            };
            _vk.CmdClearColorImage(commandBuffer, image.NativeImage, ImageLayout.TransferDstOptimal, &clear, 1, &range);

            var endResult = _vk.EndCommandBuffer(commandBuffer);
            if (endResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-clear command-buffer end failed: {endResult}.");
            var fenceInfo = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
            var fenceResult = _vk.CreateFence(_device, &fenceInfo, null, out fence);
            if (fenceResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-clear fence creation failed: {fenceResult}.");
            var submitInfo = new SubmitInfo { SType = StructureType.SubmitInfo, CommandBufferCount = 1, PCommandBuffers = &commandBuffer };
            var submitResult = SubmitQueue(1, &submitInfo, fence);
            if (submitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-clear queue submission failed: {submitResult}.");
            submitted = true;
            var waitResult = _vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue);
            if (waitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-clear fence wait failed: {waitResult}.");
            completed = true;
        }
        finally
        {
            if (submitted && !completed)
                BestEffortWaitForDeviceIdle();
            if (fence.Handle != 0)
                _vk.DestroyFence(_device, fence, null);
            if (commandAllocated)
                _vk.FreeCommandBuffers(_device, _commandPool, 1, &commandBuffer);
        }
    }

    private void SubmitImageReadback(VulkanOffscreenImage image, VulkanGpuBuffer destination)
    {
        CommandBuffer commandBuffer = default;
        Fence fence = default;
        var commandAllocated = false;
        var submitted = false;
        var completed = false;
        try
        {
            var allocateInfo = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = _commandPool,
                Level = CommandBufferLevel.Primary,
                CommandBufferCount = 1
            };
            var allocateResult = _vk.AllocateCommandBuffers(_device, &allocateInfo, &commandBuffer);
            if (allocateResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-readback command-buffer allocation failed: {allocateResult}.");
            commandAllocated = true;
            var beginInfo = new CommandBufferBeginInfo
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };
            var beginResult = _vk.BeginCommandBuffer(commandBuffer, &beginInfo);
            if (beginResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-readback command-buffer begin failed: {beginResult}.");

            var copy = new BufferImageCopy
            {
                BufferOffset = 0,
                BufferRowLength = 0,
                BufferImageHeight = 0,
                ImageSubresource = new ImageSubresourceLayers
                {
                    AspectMask = ImageAspectFlags.ColorBit,
                    MipLevel = 0,
                    BaseArrayLayer = 0,
                    LayerCount = 1
                },
                ImageOffset = new Offset3D(0, 0, 0),
                ImageExtent = new Extent3D(image.Width, image.Height, 1)
            };
            _vk.CmdCopyImageToBuffer(
                commandBuffer,
                image.NativeImage,
                ImageLayout.TransferSrcOptimal,
                destination.NativeBuffer,
                1,
                &copy);

            var hostBarrier = new BufferMemoryBarrier
            {
                SType = StructureType.BufferMemoryBarrier,
                SrcAccessMask = AccessFlags.TransferWriteBit,
                DstAccessMask = AccessFlags.HostReadBit,
                SrcQueueFamilyIndex = uint.MaxValue,
                DstQueueFamilyIndex = uint.MaxValue,
                Buffer = destination.NativeBuffer,
                Offset = 0,
                Size = ulong.MaxValue
            };
            _vk.CmdPipelineBarrier(
                commandBuffer,
                PipelineStageFlags.TransferBit,
                PipelineStageFlags.HostBit,
                0,
                0, null,
                1, &hostBarrier,
                0, null);

            var endResult = _vk.EndCommandBuffer(commandBuffer);
            if (endResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-readback command-buffer end failed: {endResult}.");
            var fenceInfo = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
            var fenceResult = _vk.CreateFence(_device, &fenceInfo, null, out fence);
            if (fenceResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-readback fence creation failed: {fenceResult}.");
            var submitInfo = new SubmitInfo { SType = StructureType.SubmitInfo, CommandBufferCount = 1, PCommandBuffers = &commandBuffer };
            var submitResult = SubmitQueue(1, &submitInfo, fence);
            if (submitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-readback queue submission failed: {submitResult}.");
            submitted = true;
            var waitResult = _vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue);
            if (waitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-readback fence wait failed: {waitResult}.");
            completed = true;
        }
        finally
        {
            if (submitted && !completed)
                BestEffortWaitForDeviceIdle();
            if (fence.Handle != 0)
                _vk.DestroyFence(_device, fence, null);
            if (commandAllocated)
                _vk.FreeCommandBuffers(_device, _commandPool, 1, &commandBuffer);
        }
    }

    private void SubmitImageTransition(
        VulkanOffscreenImage image,
        ImageLayout oldLayout,
        ImageLayout newLayout,
        PipelineStageFlags sourceStage,
        PipelineStageFlags destinationStage,
        AccessFlags sourceAccess,
        AccessFlags destinationAccess)
    {
        CommandBuffer commandBuffer = default;
        Fence fence = default;
        var commandAllocated = false;
        var submitted = false;
        var completed = false;

        try
        {
            var allocateInfo = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = _commandPool,
                Level = CommandBufferLevel.Primary,
                CommandBufferCount = 1
            };
            var allocateResult = _vk.AllocateCommandBuffers(_device, &allocateInfo, &commandBuffer);
            if (allocateResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-transition command-buffer allocation failed: {allocateResult}.");
            commandAllocated = true;

            var beginInfo = new CommandBufferBeginInfo
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };
            var beginResult = _vk.BeginCommandBuffer(commandBuffer, &beginInfo);
            if (beginResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-transition command-buffer begin failed: {beginResult}.");

            var barrier = new ImageMemoryBarrier
            {
                SType = StructureType.ImageMemoryBarrier,
                SrcAccessMask = sourceAccess,
                DstAccessMask = destinationAccess,
                OldLayout = oldLayout,
                NewLayout = newLayout,
                SrcQueueFamilyIndex = uint.MaxValue,
                DstQueueFamilyIndex = uint.MaxValue,
                Image = image.NativeImage,
                SubresourceRange = new ImageSubresourceRange(ImageAspectFlags.ColorBit, 0, 1, 0, 1)
            };
            _vk.CmdPipelineBarrier(
                commandBuffer,
                sourceStage,
                destinationStage,
                0,
                0, null,
                0, null,
                1, &barrier);

            var endResult = _vk.EndCommandBuffer(commandBuffer);
            if (endResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-transition command-buffer end failed: {endResult}.");

            var fenceInfo = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
            var fenceResult = _vk.CreateFence(_device, &fenceInfo, null, out fence);
            if (fenceResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-transition fence creation failed: {fenceResult}.");

            var submitInfo = new SubmitInfo
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &commandBuffer
            };
            var submitResult = SubmitQueue(1, &submitInfo, fence);
            if (submitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-transition queue submission failed: {submitResult}.");
            submitted = true;

            var waitResult = _vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue);
            if (waitResult != Result.Success)
                throw new InvalidOperationException($"Vulkan image-transition fence wait failed: {waitResult}.");
            completed = true;
        }
        finally
        {
            if (submitted && !completed)
                BestEffortWaitForDeviceIdle();
            if (fence.Handle != 0)
                _vk.DestroyFence(_device, fence, null);
            if (commandAllocated)
                _vk.FreeCommandBuffers(_device, _commandPool, 1, &commandBuffer);
        }
    }

    /// <summary>Releases an offscreen image while holding the device lifetime lock.</summary>
    internal void DisposeImage(VulkanOffscreenImage image)
    {
        lock (_sync)
        {
            if (_disposed || image.IsDisposed)
                return;
            image.DestroyNative(_vk, _device);
            _images.Remove(image);
        }
    }

    /// <summary>Releases a child allocation while holding the device lifetime lock.</summary>
    internal void DisposeBuffer(VulkanGpuBuffer buffer)
    {
        lock (_sync)
        {
            if (_disposed || buffer.IsDisposed)
                return;
            buffer.DestroyNative(_vk, _device);
            _buffers.Remove(buffer);
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        lock (_sync)
        {
            if (_disposed)
                return ValueTask.CompletedTask;

            var idleResult = _ownsDevice ? _vk.DeviceWaitIdle(_device) : Result.Success;
            // Graphics pipelines are device-owned and are safe to retire after all frame fences complete.
            DisposeGraphicsPipelineCache();
            DisposeStaticBufferCache();
            // Generation-scoped depth attachments are Visualize-owned child objects. The host
            // must have completed all GPU use before disposing a borrowed device wrapper.
            DisposeAllBorrowedDepthAttachments();
            // Borrowed image views are Visualize-owned child objects. The host must have completed
            // all GPU use before disposing a borrowed device wrapper; never destroy runtime images.
            foreach (var borrowedView in _borrowedImageViews)
            {
                borrowedView.InvalidateFromOwner();
                _vk.DestroyImageView(_device, borrowedView.NativeHandle, null);
            }
            _borrowedImageViews.Clear();
            foreach (var image in _images)
                image.DestroyNative(_vk, _device);
            _images.Clear();
            foreach (var buffer in _buffers)
                buffer.DestroyNative(_vk, _device);
            _buffers.Clear();

            _vk.DestroyCommandPool(_device, _commandPool, null);
            if (_ownsDevice)
                _vk.DestroyDevice(_device, null);
            if (_ownsInstance)
                _vk.DestroyInstance(_instance, null);
            if (_ownsVulkanApi)
                _vk.Dispose();
            _disposed = true;

            if (idleResult != Result.Success)
                throw new InvalidOperationException($"Vulkan device idle wait failed during disposal: {idleResult}.");
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Waits for idle only when this wrapper owns the logical device.</summary>
    /// <remarks>
    /// A borrowed host device may be shared with OpenXR and other host components; Visualize must
    /// never impose a device-wide idle wait on that host-owned device.
    /// </remarks>
    private void BestEffortWaitForDeviceIdle()
    {
        if (_ownsDevice)
            _vk.DeviceWaitIdle(_device);
    }

    /// <summary>Submits work while honoring the host's shared external-synchronization gate.</summary>
    /// <remarks>
    /// Borrowed contexts must pass the same gate used by every host component that submits to this
    /// VkQueue. Owned contexts use a private gate because their queue is private to this device.
    /// </remarks>
    private Result SubmitQueue(uint submitCount, SubmitInfo* submitInfos, Fence fence)
    {
        lock (_queueSynchronization)
            return _vk.QueueSubmit(_graphicsQueue, submitCount, submitInfos, fence);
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
