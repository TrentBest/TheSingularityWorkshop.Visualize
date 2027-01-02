using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Numerics;
using System.Text;
using Silk.NET.Vulkan;
using VulkanBuffer = Silk.NET.Vulkan.Buffer;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

public sealed unsafe partial class VulkanGpuDevice
{
    /// <summary>
    /// Renders one indexed draw, including its encoded instance range, from the existing Visualize
    /// array-first workload into an owned offscreen image and returns its tightly packed pixel readback.
    /// </summary>
    /// <remarks>
    /// This graphics path uses a position-only vertex stream (XYZ float32), uint32 indices,
    /// the existing 80-byte row-major instance records (matrix followed by RGBA), a cleared
    /// depth attachment with LESS comparison, and a caller-supplied reproducible SPIR-V pair.
    /// The optional compute path uses one storage-buffer descriptor and an explicit dependency.
    /// The workload encoder
    /// compacts the requested FirstInstance range, so the Vulkan draw's firstInstance is zero.
    /// </remarks>
    public ValueTask<byte[]> RenderIndexedAsync(
        VulkanOffscreenImage image,
        VisualizerWorkloadBytes workload,
        ReadOnlyMemory<byte> vertexShaderSpirV,
        ReadOnlyMemory<byte> fragmentShaderSpirV,
        CancellationToken cancellationToken = default) =>
        RenderIndexedCoreAsync(
            image, workload, vertexShaderSpirV, fragmentShaderSpirV, null, null,
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity), cancellationToken);

    /// <summary>
    /// Runs a compute shader against the instance buffer, makes its writes visible to vertex input,
    /// then renders that same buffer through the indexed-instanced graphics pipeline.
    /// </summary>
    /// <remarks>
    /// This is a same-queue proof path. The compute shader receives one storage-buffer descriptor
    /// containing the existing 80-byte instance records. Its output buffer is also bound as the
    /// graphics instance-rate stream after an explicit compute-write to vertex-attribute-read barrier.
    /// </remarks>
    public ValueTask<byte[]> RenderIndexedWithComputeAsync(
        VulkanOffscreenImage image,
        VisualizerWorkloadBytes workload,
        ReadOnlyMemory<byte> computeShaderSpirV,
        ReadOnlyMemory<byte> vertexShaderSpirV,
        ReadOnlyMemory<byte> fragmentShaderSpirV,
        CancellationToken cancellationToken = default) =>
        RenderIndexedCoreAsync(
            image, workload, vertexShaderSpirV, fragmentShaderSpirV, computeShaderSpirV, null,
            new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity), cancellationToken);

    /// <summary>Renders every ordered draw in one packed Visualize frame through one offscreen render pass.</summary>
    /// <remarks>
    /// Unique geometry and instance resources are uploaded once. Each original draw remains a
    /// distinct vkCmdDrawIndexed operation with its own index, vertex, and instance ranges.
    /// This path deliberately does not include compute dispatch.
    /// </remarks>
    public ValueTask<byte[]> RenderFrameAsync(
        VulkanOffscreenImage image,
        VisualizerFrameWorkload frameWorkload,
        ReadOnlyMemory<byte> vertexShaderSpirV,
        ReadOnlyMemory<byte> fragmentShaderSpirV,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frameWorkload);
        var workload = new VisualizerWorkloadBytes(
            frameWorkload.Vertices,
            frameWorkload.Indices,
            frameWorkload.Instances);
        return RenderIndexedCoreAsync(
            image, workload, vertexShaderSpirV, fragmentShaderSpirV, null, frameWorkload.Draws,
            frameWorkload.View, cancellationToken);
    }

    /// <summary>
    /// Renders one indexed Visualize workload into a currently acquired and waited runtime-owned color image.
    /// </summary>
    /// <remarks>
    /// The paired depth attachment is Visualize-owned and generation-scoped. The host retains ownership
    /// of the color image and must keep its acquisition lease live until this method returns successfully.
    /// A successful result means the submission fence has signaled and the host may release that image.
    /// This first external-target path supports one framebuffer layer per call; stereo eyes are rendered
    /// independently using their respective OpenXR swapchain images and view/projection constants.
    /// </remarks>
    public ValueTask<VulkanBorrowedRenderCompletion> RenderBorrowedAsync(
        VulkanBorrowedImageView colorImage,
        VulkanBorrowedDepthAttachment depthAttachment,
        VisualizerWorkloadBytes workload,
        ReadOnlyMemory<byte> vertexShaderSpirV,
        ReadOnlyMemory<byte> fragmentShaderSpirV,
        VisualizerView view,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(colorImage);
        ArgumentNullException.ThrowIfNull(depthAttachment);
        colorImage.ValidateForUse();
        depthAttachment.ValidateFor(colorImage);
        var renderTarget = VulkanRenderTargetDescription.FromBorrowedColor(colorImage, depthAttachment);
        if (renderTarget.LayerCount != 1)
            throw new NotSupportedException(
                "The current borrowed renderer submits one framebuffer layer per call; array-layer multiview is not enabled.");

        RenderIndexedCoreAsync(
            null, workload, vertexShaderSpirV, fragmentShaderSpirV, null, null,
            view, cancellationToken, renderTarget, colorImage, depthAttachment)
            .GetAwaiter()
            .GetResult();

        return ValueTask.FromResult(new VulkanBorrowedRenderCompletion(
            colorImage.SwapchainGeneration,
            colorImage.ImageIndex));
    }

    /// <summary>Renders every ordered draw in a packed Visualizer frame into one borrowed OpenXR color image.</summary>
    /// <remarks>
    /// The frame workload is resolved and packed by Visualize's existing resource planner and workload
    /// encoder. Each original Renderer draw remains a distinct indexed draw in command order. The host
    /// retains the runtime image lease until this method returns after the submission fence signals.
    /// </remarks>
    public ValueTask<VulkanBorrowedRenderCompletion> RenderBorrowedFrameAsync(
        VulkanBorrowedImageView colorImage,
        VulkanBorrowedDepthAttachment depthAttachment,
        VisualizerFrameWorkload frameWorkload,
        ReadOnlyMemory<byte> vertexShaderSpirV,
        ReadOnlyMemory<byte> fragmentShaderSpirV,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(colorImage);
        ArgumentNullException.ThrowIfNull(depthAttachment);
        ArgumentNullException.ThrowIfNull(frameWorkload);
        colorImage.ValidateForUse();
        depthAttachment.ValidateFor(colorImage);
        var renderTarget = VulkanRenderTargetDescription.FromBorrowedColor(colorImage, depthAttachment);
        if (renderTarget.LayerCount != 1)
            throw new NotSupportedException(
                "The current borrowed renderer submits one framebuffer layer per call; array-layer multiview is not enabled.");

        var workload = new VisualizerWorkloadBytes(
            frameWorkload.Vertices,
            frameWorkload.Indices,
            frameWorkload.Instances);
        RenderIndexedCoreAsync(
            null, workload, vertexShaderSpirV, fragmentShaderSpirV, null, frameWorkload.Draws,
            frameWorkload.View, cancellationToken, renderTarget, colorImage, depthAttachment)
            .GetAwaiter()
            .GetResult();

        return ValueTask.FromResult(new VulkanBorrowedRenderCompletion(
            colorImage.SwapchainGeneration,
            colorImage.ImageIndex));
    }

    private ValueTask<byte[]> RenderIndexedCoreAsync(
        VulkanOffscreenImage? image,
        VisualizerWorkloadBytes workload,
        ReadOnlyMemory<byte> vertexShaderSpirV,
        ReadOnlyMemory<byte> fragmentShaderSpirV,
        ReadOnlyMemory<byte>? computeShaderSpirV,
        IReadOnlyList<VisualizerFrameDrawRange>? frameDraws,
        VisualizerView frameView,
        CancellationToken cancellationToken,
        VulkanRenderTargetDescription? borrowedRenderTarget = null,
        VulkanBorrowedImageView? borrowedColorImage = null,
        VulkanBorrowedDepthAttachment? borrowedDepthAttachment = null)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            if (image is null && borrowedRenderTarget is null)
                throw new ArgumentNullException(nameof(image), "An owned offscreen image or validated borrowed render target is required.");
            ArgumentNullException.ThrowIfNull(workload);
            if (image is not null)
            {
                if (!ReferenceEquals(image.Owner, this) || image.IsDisposed)
                    throw new ArgumentException("The image is not a live resource owned by this Vulkan device.", nameof(image));
                if (image.CurrentLayout != ImageLayout.ColorAttachmentOptimal)
                    throw new InvalidOperationException("The offscreen image must be in ColorAttachmentOptimal before rendering.");
            }
            if (borrowedColorImage is not null)
            {
                if (!ReferenceEquals(borrowedColorImage.Owner, this) ||
                    !_borrowedImageViews.Contains(borrowedColorImage))
                    throw new ArgumentException("The borrowed color view is not owned by this Vulkan device.", nameof(borrowedColorImage));
                if (borrowedDepthAttachment is null ||
                    !_borrowedDepthAttachments.Contains(borrowedDepthAttachment))
                    throw new ArgumentException("The borrowed depth attachment is not owned by this Vulkan device.", nameof(borrowedDepthAttachment));
                borrowedDepthAttachment.ValidateFor(borrowedColorImage);
            }
            else if (borrowedDepthAttachment is not null)
            {
                throw new ArgumentException("A borrowed depth attachment requires its paired borrowed color view.", nameof(borrowedDepthAttachment));
            }
            if (computeShaderSpirV.HasValue && !SupportsCompute)
                throw new InvalidOperationException("Compute-to-render requires a queue family with both graphics and compute capabilities.");
            if (workload.VertexCount < 3 || workload.IndexCount < 3)
                throw new ArgumentException("An indexed triangle requires at least three vertices and three indices.", nameof(workload));
            if (workload.Vertices.Length % VisualizerWorkloadEncoder.VertexStrideBytes != 0 ||
                workload.Indices.Length % VisualizerWorkloadEncoder.IndexStrideBytes != 0)
                throw new ArgumentException("The Visualize array-first vertex/index byte lengths are invalid.", nameof(workload));
            if (workload.Instances.Length == 0 ||
                workload.Instances.Length % VisualizerWorkloadEncoder.InstanceStrideBytes != 0 ||
                workload.InstanceCount <= 0)
                throw new ArgumentException("The Visualize instance byte array is invalid or empty.", nameof(workload));
            if (frameDraws is not null)
                ValidateFrameDrawRanges(workload, frameDraws);
            if (computeShaderSpirV.HasValue && frameDraws is not null)
                throw new ArgumentException("Compute-to-render is currently supported only by the single-draw workload API.", nameof(frameDraws));
            ValidateSpirV(vertexShaderSpirV, nameof(vertexShaderSpirV));
            ValidateSpirV(fragmentShaderSpirV, nameof(fragmentShaderSpirV));
            if (computeShaderSpirV.HasValue)
                ValidateSpirV(computeShaderSpirV.Value, nameof(computeShaderSpirV));
            cancellationToken.ThrowIfCancellationRequested();
            var renderTarget = borrowedRenderTarget ?? VulkanRenderTargetDescription.FromOffscreen(image!);
            renderTarget.RequireDepthAttachment();
            var graphicsPipelineKey = new VulkanGraphicsPipelineKey(
                renderTarget.ColorFormat,
                renderTarget.DepthFormat!.Value,
                renderTarget.Extent.Width,
                renderTarget.Extent.Height,
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(vertexShaderSpirV.Span)),
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(fragmentShaderSpirV.Span)));
            var hasCachedGraphicsPipeline = _graphicsPipelineCache.TryGetValue(
                graphicsPipelineKey, out var cachedGraphicsPipeline);

            VulkanGpuBuffer? vertexBuffer = null;
            VulkanGpuBuffer? indexBuffer = null;
            VulkanGpuBuffer? instanceBuffer = null;
            ShaderModule vertexModule = default;
            ShaderModule fragmentModule = default;
            ShaderModule computeModule = default;
            PipelineLayout pipelineLayout = default;
            PipelineLayout computePipelineLayout = default;
            DescriptorSetLayout computeDescriptorSetLayout = default;
            DescriptorPool computeDescriptorPool = default;
            DescriptorSet computeDescriptorSet = default;
            Pipeline computePipeline = default;
            RenderPass renderPass = default;
            Framebuffer framebuffer = default;
            Pipeline pipeline = default;
            CommandBuffer commandBuffer = default;
            Fence fence = default;
            var vertexModuleCreated = false;
            var fragmentModuleCreated = false;
            var computeModuleCreated = false;
            var computePipelineLayoutCreated = false;
            var computeDescriptorSetLayoutCreated = false;
            var computeDescriptorPoolCreated = false;
            var computePipelineCreated = false;
            var pipelineLayoutCreated = false;
            var renderPassCreated = false;
            var framebufferCreated = false;
            var pipelineCreated = false;
            var pipelineResourcesCached = false;
            var vertexBufferCached = false;
            var indexBufferCached = false;
            var instanceBufferCached = false;
            var commandAllocated = false;
            var submitted = false;
            var completed = false;

            if (hasCachedGraphicsPipeline)
            {
                pipeline = cachedGraphicsPipeline.Pipeline;
                pipelineLayout = cachedGraphicsPipeline.PipelineLayout;
                renderPass = cachedGraphicsPipeline.RenderPass;
                pipelineResourcesCached = true;
            }

            try
            {
                var vertexUsage = GpuBufferUsage.Vertex | GpuBufferUsage.TransferDestination;
                var indexUsage = GpuBufferUsage.Index | GpuBufferUsage.TransferDestination;
                vertexBuffer = GetOrCreateStaticBuffer(
                    workload.Vertices, vertexUsage, "Vulkan indexed triangle vertices", cancellationToken);
                vertexBufferCached = workload.Vertices.Length <= MaximumStaticBufferCacheEntryBytes;
                indexBuffer = GetOrCreateStaticBuffer(
                    workload.Indices, indexUsage, "Vulkan indexed draw indices", cancellationToken);
                indexBufferCached = workload.Indices.Length <= MaximumStaticBufferCacheEntryBytes;

                var instanceUsage = GpuBufferUsage.Vertex | GpuBufferUsage.TransferDestination |
                    (computeShaderSpirV.HasValue
                        ? GpuBufferUsage.ShaderRead | GpuBufferUsage.ShaderWrite
                        : GpuBufferUsage.None);
                if (computeShaderSpirV.HasValue)
                {
                    instanceBuffer = AllocateBuffer(
                        new GpuBufferDescriptor(
                            checked((ulong)workload.Instances.Length),
                            instanceUsage,
                            "Vulkan indexed draw instances"),
                        0,
                        MemoryPropertyFlags.DeviceLocalBit,
                        cancellationToken);
                    UploadAsync(instanceBuffer, workload.Instances, 0, cancellationToken).GetAwaiter().GetResult();
                }
                else
                {
                    instanceBuffer = GetOrCreateStaticBuffer(
                        workload.Instances, instanceUsage, "Vulkan indexed draw instances", cancellationToken);
                    instanceBufferCached = workload.Instances.Length <= MaximumStaticBufferCacheEntryBytes;
                }
                cancellationToken.ThrowIfCancellationRequested();

                if (!pipelineResourcesCached)
                {
                    vertexModule = CreateShaderModule(vertexShaderSpirV);
                    vertexModuleCreated = true;
                    fragmentModule = CreateShaderModule(fragmentShaderSpirV);
                    fragmentModuleCreated = true;
                }

                if (computeShaderSpirV.HasValue)
                {
                    computeModule = CreateShaderModule(computeShaderSpirV.Value);
                    computeModuleCreated = true;

                    var descriptorBinding = new DescriptorSetLayoutBinding
                    {
                        Binding = 0,
                        DescriptorType = DescriptorType.StorageBuffer,
                        DescriptorCount = 1,
                        StageFlags = ShaderStageFlags.ComputeBit
                    };
                    var descriptorLayoutInfo = new DescriptorSetLayoutCreateInfo
                    {
                        SType = StructureType.DescriptorSetLayoutCreateInfo,
                        BindingCount = 1,
                        PBindings = &descriptorBinding
                    };
                    var descriptorLayoutResult = _vk.CreateDescriptorSetLayout(
                        _device, &descriptorLayoutInfo, null, out computeDescriptorSetLayout);
                    if (descriptorLayoutResult != Result.Success)
                        throw new InvalidOperationException($"Vulkan compute descriptor-set-layout creation failed: {descriptorLayoutResult}.");
                    computeDescriptorSetLayoutCreated = true;

                    var poolSize = new DescriptorPoolSize
                    {
                        Type = DescriptorType.StorageBuffer,
                        DescriptorCount = 1
                    };
                    var descriptorPoolInfo = new DescriptorPoolCreateInfo
                    {
                        SType = StructureType.DescriptorPoolCreateInfo,
                        MaxSets = 1,
                        PoolSizeCount = 1,
                        PPoolSizes = &poolSize
                    };
                    var descriptorPoolResult = _vk.CreateDescriptorPool(
                        _device, &descriptorPoolInfo, null, out computeDescriptorPool);
                    if (descriptorPoolResult != Result.Success)
                        throw new InvalidOperationException($"Vulkan compute descriptor-pool creation failed: {descriptorPoolResult}.");
                    computeDescriptorPoolCreated = true;

                    var setLayout = computeDescriptorSetLayout;
                    var descriptorAllocateInfo = new DescriptorSetAllocateInfo
                    {
                        SType = StructureType.DescriptorSetAllocateInfo,
                        DescriptorPool = computeDescriptorPool,
                        DescriptorSetCount = 1,
                        PSetLayouts = &setLayout
                    };
                    var descriptorAllocateResult = _vk.AllocateDescriptorSets(
                        _device, &descriptorAllocateInfo, &computeDescriptorSet);
                    if (descriptorAllocateResult != Result.Success)
                        throw new InvalidOperationException($"Vulkan compute descriptor-set allocation failed: {descriptorAllocateResult}.");

                    var descriptorBufferInfo = new DescriptorBufferInfo
                    {
                        Buffer = instanceBuffer.NativeBuffer,
                        Offset = 0,
                        Range = checked((ulong)workload.Instances.Length)
                    };
                    var descriptorWrite = new WriteDescriptorSet
                    {
                        SType = StructureType.WriteDescriptorSet,
                        DstSet = computeDescriptorSet,
                        DstBinding = 0,
                        DescriptorCount = 1,
                        DescriptorType = DescriptorType.StorageBuffer,
                        PBufferInfo = &descriptorBufferInfo
                    };
                    _vk.UpdateDescriptorSets(_device, 1, &descriptorWrite, 0, null);

                    var computeLayoutInfo = new PipelineLayoutCreateInfo
                    {
                        SType = StructureType.PipelineLayoutCreateInfo,
                        SetLayoutCount = 1,
                        PSetLayouts = &setLayout
                    };
                    var computeLayoutResult = _vk.CreatePipelineLayout(
                        _device, &computeLayoutInfo, null, out computePipelineLayout);
                    if (computeLayoutResult != Result.Success)
                        throw new InvalidOperationException($"Vulkan compute pipeline-layout creation failed: {computeLayoutResult}.");
                    computePipelineLayoutCreated = true;

                    var computeEntryPoint = Encoding.ASCII.GetBytes("main\0");
                    fixed (byte* pComputeEntryPoint = computeEntryPoint)
                    {
                        var computeStage = new PipelineShaderStageCreateInfo
                        {
                            SType = StructureType.PipelineShaderStageCreateInfo,
                            Stage = ShaderStageFlags.ComputeBit,
                            Module = computeModule,
                            PName = pComputeEntryPoint
                        };
                        var computePipelineInfo = new ComputePipelineCreateInfo
                        {
                            SType = StructureType.ComputePipelineCreateInfo,
                            Stage = computeStage,
                            Layout = computePipelineLayout,
                            BasePipelineIndex = -1
                        };
                        var computePipelineResult = _vk.CreateComputePipelines(
                            _device, default, 1, &computePipelineInfo, null, out computePipeline);
                        if (computePipelineResult != Result.Success)
                            throw new InvalidOperationException($"Vulkan compute-pipeline creation failed: {computePipelineResult}.");
                        computePipelineCreated = true;
                    }
                }

                if (!pipelineResourcesCached)
                {
                var framePushConstantRange = new PushConstantRange
                {
                    StageFlags = ShaderStageFlags.VertexBit,
                    Offset = 0,
                    Size = 128
                };
                var layoutInfo = new PipelineLayoutCreateInfo
                {
                    SType = StructureType.PipelineLayoutCreateInfo,
                    PushConstantRangeCount = 1,
                    PPushConstantRanges = &framePushConstantRange
                };
                var layoutResult = _vk.CreatePipelineLayout(_device, &layoutInfo, null, out pipelineLayout);
                if (layoutResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan graphics pipeline-layout creation failed: {layoutResult}.");
                pipelineLayoutCreated = true;

                var attachment = new AttachmentDescription
                {
                    Format = renderTarget.ColorFormat,
                    Samples = SampleCountFlags.Count1Bit,
                    LoadOp = AttachmentLoadOp.Clear,
                    StoreOp = AttachmentStoreOp.Store,
                    StencilLoadOp = AttachmentLoadOp.DontCare,
                    StencilStoreOp = AttachmentStoreOp.DontCare,
                    InitialLayout = ImageLayout.ColorAttachmentOptimal,
                    FinalLayout = ImageLayout.ColorAttachmentOptimal
                };
                var depthAttachment = new AttachmentDescription
                {
                    Format = renderTarget.DepthFormat!.Value,
                    Samples = SampleCountFlags.Count1Bit,
                    LoadOp = AttachmentLoadOp.Clear,
                    StoreOp = AttachmentStoreOp.DontCare,
                    StencilLoadOp = AttachmentLoadOp.DontCare,
                    StencilStoreOp = AttachmentStoreOp.DontCare,
                    InitialLayout = ImageLayout.Undefined,
                    FinalLayout = ImageLayout.DepthStencilAttachmentOptimal
                };
                var attachments = stackalloc AttachmentDescription[2];
                attachments[0] = attachment;
                attachments[1] = depthAttachment;
                var colorReference = new AttachmentReference
                {
                    Attachment = 0,
                    Layout = ImageLayout.ColorAttachmentOptimal
                };
                var depthReference = new AttachmentReference
                {
                    Attachment = 1,
                    Layout = ImageLayout.DepthStencilAttachmentOptimal
                };
                var subpass = new SubpassDescription
                {
                    PipelineBindPoint = PipelineBindPoint.Graphics,
                    ColorAttachmentCount = 1,
                    PColorAttachments = &colorReference,
                    PDepthStencilAttachment = &depthReference
                };
                var dependency = new SubpassDependency
                {
                    SrcSubpass = uint.MaxValue,
                    DstSubpass = 0,
                    SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit |
                                   PipelineStageFlags.EarlyFragmentTestsBit,
                    DstStageMask = PipelineStageFlags.ColorAttachmentOutputBit |
                                   PipelineStageFlags.EarlyFragmentTestsBit,
                    DstAccessMask = AccessFlags.ColorAttachmentWriteBit |
                                    AccessFlags.DepthStencilAttachmentReadBit |
                                    AccessFlags.DepthStencilAttachmentWriteBit
                };
                var renderPassInfo = new RenderPassCreateInfo
                {
                    SType = StructureType.RenderPassCreateInfo,
                    AttachmentCount = 2,
                    PAttachments = attachments,
                    SubpassCount = 1,
                    PSubpasses = &subpass,
                    DependencyCount = 1,
                    PDependencies = &dependency
                };
                var renderPassResult = _vk.CreateRenderPass(_device, &renderPassInfo, null, out renderPass);
                if (renderPassResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen render-pass creation failed: {renderPassResult}.");
                renderPassCreated = true;

                }

                var imageViews = stackalloc ImageView[2];
                imageViews[0] = renderTarget.ColorView;
                imageViews[1] = renderTarget.DepthView!.Value;
                var framebufferInfo = new FramebufferCreateInfo
                {
                    SType = StructureType.FramebufferCreateInfo,
                    RenderPass = renderPass,
                    AttachmentCount = 2,
                    PAttachments = imageViews,
                    Width = renderTarget.Extent.Width,
                    Height = renderTarget.Extent.Height,
                    Layers = 1
                };
                var framebufferResult = _vk.CreateFramebuffer(_device, &framebufferInfo, null, out framebuffer);
                if (framebufferResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen framebuffer creation failed: {framebufferResult}.");
                framebufferCreated = true;

                if (!pipelineResourcesCached)
                {
                var entryPoint = Encoding.ASCII.GetBytes("main\0");
                fixed (byte* pEntryPoint = entryPoint)
                {
                    var stages = stackalloc PipelineShaderStageCreateInfo[2];
                    stages[0] = new PipelineShaderStageCreateInfo
                    {
                        SType = StructureType.PipelineShaderStageCreateInfo,
                        Stage = ShaderStageFlags.VertexBit,
                        Module = vertexModule,
                        PName = pEntryPoint
                    };
                    stages[1] = new PipelineShaderStageCreateInfo
                    {
                        SType = StructureType.PipelineShaderStageCreateInfo,
                        Stage = ShaderStageFlags.FragmentBit,
                        Module = fragmentModule,
                        PName = pEntryPoint
                    };

                    var bindings = stackalloc VertexInputBindingDescription[2];
                    bindings[0] = new VertexInputBindingDescription
                    {
                        Binding = 0,
                        Stride = checked((uint)VisualizerWorkloadEncoder.VertexStrideBytes),
                        InputRate = VertexInputRate.Vertex
                    };
                    bindings[1] = new VertexInputBindingDescription
                    {
                        Binding = 1,
                        Stride = checked((uint)VisualizerWorkloadEncoder.InstanceStrideBytes),
                        InputRate = VertexInputRate.Instance
                    };
                    var attributes = stackalloc VertexInputAttributeDescription[6];
                    attributes[0] = new VertexInputAttributeDescription
                    {
                        Location = 0,
                        Binding = 0,
                        Format = Format.R32G32B32Sfloat,
                        Offset = 0
                    };
                    for (uint row = 0; row < 4; row++)
                    {
                        attributes[row + 1] = new VertexInputAttributeDescription
                        {
                            Location = row + 1,
                            Binding = 1,
                            Format = Format.R32G32B32A32Sfloat,
                            Offset = row * 16
                        };
                    }
                    attributes[5] = new VertexInputAttributeDescription
                    {
                        Location = 5,
                        Binding = 1,
                        Format = Format.R32G32B32A32Sfloat,
                        Offset = 64
                    };
                    var vertexInput = new PipelineVertexInputStateCreateInfo
                    {
                        SType = StructureType.PipelineVertexInputStateCreateInfo,
                        VertexBindingDescriptionCount = 2,
                        PVertexBindingDescriptions = bindings,
                        VertexAttributeDescriptionCount = 6,
                        PVertexAttributeDescriptions = attributes
                    };
                    var inputAssembly = new PipelineInputAssemblyStateCreateInfo
                    {
                        SType = StructureType.PipelineInputAssemblyStateCreateInfo,
                        Topology = PrimitiveTopology.TriangleList
                    };
                    var viewport = new Viewport
                    {
                        X = 0,
                        Y = 0,
                        Width = renderTarget.Extent.Width,
                        Height = renderTarget.Extent.Height,
                        MinDepth = 0,
                        MaxDepth = 1
                    };
                    var scissor = new Rect2D
                    {
                        Offset = new Offset2D(0, 0),
                        Extent = renderTarget.Extent
                    };
                    var viewportState = new PipelineViewportStateCreateInfo
                    {
                        SType = StructureType.PipelineViewportStateCreateInfo,
                        ViewportCount = 1,
                        PViewports = &viewport,
                        ScissorCount = 1,
                        PScissors = &scissor
                    };
                    var rasterization = new PipelineRasterizationStateCreateInfo
                    {
                        SType = StructureType.PipelineRasterizationStateCreateInfo,
                        PolygonMode = PolygonMode.Fill,
                        CullMode = CullModeFlags.None,
                        FrontFace = FrontFace.CounterClockwise,
                        LineWidth = 1
                    };
                    var multisample = new PipelineMultisampleStateCreateInfo
                    {
                        SType = StructureType.PipelineMultisampleStateCreateInfo,
                        RasterizationSamples = SampleCountFlags.Count1Bit
                    };
                    var blendAttachment = new PipelineColorBlendAttachmentState
                    {
                        ColorWriteMask = ColorComponentFlags.RBit |
                                         ColorComponentFlags.GBit |
                                         ColorComponentFlags.BBit |
                                         ColorComponentFlags.ABit
                    };
                    var blend = new PipelineColorBlendStateCreateInfo
                    {
                        SType = StructureType.PipelineColorBlendStateCreateInfo,
                        AttachmentCount = 1,
                        PAttachments = &blendAttachment
                    };
                    var depthStencil = new PipelineDepthStencilStateCreateInfo
                    {
                        SType = StructureType.PipelineDepthStencilStateCreateInfo,
                        DepthTestEnable = true,
                        DepthWriteEnable = true,
                        DepthCompareOp = CompareOp.Less,
                        DepthBoundsTestEnable = false,
                        StencilTestEnable = false
                    };
                    var pipelineInfo = new GraphicsPipelineCreateInfo
                    {
                        SType = StructureType.GraphicsPipelineCreateInfo,
                        StageCount = 2,
                        PStages = stages,
                        PVertexInputState = &vertexInput,
                        PInputAssemblyState = &inputAssembly,
                        PViewportState = &viewportState,
                        PRasterizationState = &rasterization,
                        PMultisampleState = &multisample,
                        PDepthStencilState = &depthStencil,
                        PColorBlendState = &blend,
                        Layout = pipelineLayout,
                        RenderPass = renderPass,
                        Subpass = 0
                    };
                    var pipelineResult = _vk.CreateGraphicsPipelines(
                        _device, default, 1, &pipelineInfo, null, out pipeline);
                    if (pipelineResult != Result.Success)
                        throw new InvalidOperationException($"Vulkan indexed graphics-pipeline creation failed: {pipelineResult}.");
                    pipelineCreated = true;
                }

                    _graphicsPipelineCache.Add(
                        graphicsPipelineKey,
                        new VulkanGraphicsPipelineResources(pipeline, pipelineLayout, renderPass));
                    pipelineResourcesCached = true;

                }

                cancellationToken.ThrowIfCancellationRequested();

                var allocateInfo = new CommandBufferAllocateInfo
                {
                    SType = StructureType.CommandBufferAllocateInfo,
                    CommandPool = _commandPool,
                    Level = CommandBufferLevel.Primary,
                    CommandBufferCount = 1
                };
                var allocateResult = _vk.AllocateCommandBuffers(_device, &allocateInfo, &commandBuffer);
                if (allocateResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw command-buffer allocation failed: {allocateResult}.");
                commandAllocated = true;

                var beginInfo = new CommandBufferBeginInfo
                {
                    SType = StructureType.CommandBufferBeginInfo,
                    Flags = CommandBufferUsageFlags.OneTimeSubmitBit
                };
                var beginResult = _vk.BeginCommandBuffer(commandBuffer, &beginInfo);
                if (beginResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw command-buffer begin failed: {beginResult}.");

                if (computeShaderSpirV.HasValue)
                {
                    _vk.CmdBindPipeline(commandBuffer, PipelineBindPoint.Compute, computePipeline);
                    var descriptorSet = computeDescriptorSet;
                    _vk.CmdBindDescriptorSets(
                        commandBuffer,
                        PipelineBindPoint.Compute,
                        computePipelineLayout,
                        0,
                        1,
                        &descriptorSet,
                        0,
                        null);
                    _vk.CmdDispatch(commandBuffer, 1, 1, 1);

                    var computeToVertexBarrier = new BufferMemoryBarrier
                    {
                        SType = StructureType.BufferMemoryBarrier,
                        SrcAccessMask = AccessFlags.ShaderWriteBit,
                        DstAccessMask = AccessFlags.VertexAttributeReadBit,
                        SrcQueueFamilyIndex = uint.MaxValue,
                        DstQueueFamilyIndex = uint.MaxValue,
                        Buffer = instanceBuffer.NativeBuffer,
                        Offset = 0,
                        Size = checked((ulong)workload.Instances.Length)
                    };
                    _vk.CmdPipelineBarrier(
                        commandBuffer,
                        PipelineStageFlags.ComputeShaderBit,
                        PipelineStageFlags.VertexInputBit,
                        DependencyFlags.None,
                        0,
                        null,
                        1,
                        &computeToVertexBarrier,
                        0,
                        null);
                }

                var clearValues = stackalloc ClearValue[2];
                ((float*)&clearValues[0])[0] = 0;
                ((float*)&clearValues[0])[1] = 0;
                ((float*)&clearValues[0])[2] = 0;
                ((float*)&clearValues[0])[3] = 1;
                ((float*)&clearValues[1])[0] = 1f;
                ((uint*)&clearValues[1])[1] = 0;
                var renderArea = new Rect2D
                {
                    Offset = new Offset2D(0, 0),
                    Extent = renderTarget.Extent
                };
                var renderBegin = new RenderPassBeginInfo
                {
                    SType = StructureType.RenderPassBeginInfo,
                    RenderPass = renderPass,
                    Framebuffer = framebuffer,
                    RenderArea = renderArea,
                    ClearValueCount = 2,
                    PClearValues = clearValues
                };
                _vk.CmdBeginRenderPass(commandBuffer, &renderBegin, SubpassContents.Inline);
                _vk.CmdBindPipeline(commandBuffer, PipelineBindPoint.Graphics, pipeline);
                var vertexHandles = stackalloc VulkanBuffer[2];
                vertexHandles[0] = vertexBuffer.NativeBuffer;
                vertexHandles[1] = instanceBuffer.NativeBuffer;
                var vertexOffsets = stackalloc ulong[2];
                vertexOffsets[0] = 0;
                vertexOffsets[1] = 0;
                _vk.CmdBindVertexBuffers(commandBuffer, 0, 2, vertexHandles, vertexOffsets);
                _vk.CmdBindIndexBuffer(commandBuffer, indexBuffer.NativeBuffer, 0, IndexType.Uint32);
                var frameConstants = stackalloc float[32];
                WriteMatrixRows(frameView.View, frameConstants);
                WriteMatrixRows(frameView.Projection, frameConstants + 16);
                _vk.CmdPushConstants(
                    commandBuffer, pipelineLayout, ShaderStageFlags.VertexBit, 0, 128, frameConstants);
                if (frameDraws is null)
                {
                    _vk.CmdDrawIndexed(
                        commandBuffer,
                        checked((uint)workload.IndexCount),
                        checked((uint)workload.InstanceCount),
                        0,
                        0,
                        0);
                }
                else
                {
                    foreach (var draw in frameDraws)
                    {
                        _vk.CmdDrawIndexed(
                            commandBuffer,
                            checked((uint)draw.IndexCount),
                            checked((uint)draw.InstanceCount),
                            checked((uint)draw.FirstIndex),
                            draw.VertexOffset,
                            checked((uint)draw.FirstInstance));
                    }
                }
                _vk.CmdEndRenderPass(commandBuffer);

                var endResult = _vk.EndCommandBuffer(commandBuffer);
                if (endResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw command-buffer end failed: {endResult}.");
                var fenceInfo = new FenceCreateInfo { SType = StructureType.FenceCreateInfo };
                var fenceResult = _vk.CreateFence(_device, &fenceInfo, null, out fence);
                if (fenceResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw fence creation failed: {fenceResult}.");
                var submitInfo = new SubmitInfo
                {
                    SType = StructureType.SubmitInfo,
                    CommandBufferCount = 1,
                    PCommandBuffers = &commandBuffer
                };
                // Uploads and pipeline creation can take time. Revalidate the exact OpenXR
                // acquisition immediately before queue submission, not only at API entry.
                if (borrowedColorImage is not null)
                {
                    borrowedColorImage.ValidateForUse();
                    borrowedDepthAttachment!.ValidateFor(borrowedColorImage);
                }
                var submitResult = SubmitQueue(1, &submitInfo, fence);
                if (submitResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw queue submission failed: {submitResult}.");
                submitted = true;
                var waitResult = _vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue);
                if (waitResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw fence wait failed: {waitResult}.");
                completed = true;

                if (image is null)
                    return ValueTask.FromResult(Array.Empty<byte>());

                TransitionOffscreenImageLayoutAsync(image, ImageLayout.TransferSrcOptimal).GetAwaiter().GetResult();
                return ValueTask.FromResult(ReadbackOffscreenImageAsync(image, cancellationToken).GetAwaiter().GetResult());
            }
            finally
            {
                if (submitted && !completed)
                    BestEffortWaitForDeviceIdle();
                if (fence.Handle != 0)
                    _vk.DestroyFence(_device, fence, null);
                if (commandAllocated)
                    _vk.FreeCommandBuffers(_device, _commandPool, 1, &commandBuffer);
                if (pipelineCreated && !pipelineResourcesCached)
                    _vk.DestroyPipeline(_device, pipeline, null);
                if (computePipelineCreated)
                    _vk.DestroyPipeline(_device, computePipeline, null);
                if (computeDescriptorPoolCreated)
                    _vk.DestroyDescriptorPool(_device, computeDescriptorPool, null);
                if (computePipelineLayoutCreated)
                    _vk.DestroyPipelineLayout(_device, computePipelineLayout, null);
                if (computeDescriptorSetLayoutCreated)
                    _vk.DestroyDescriptorSetLayout(_device, computeDescriptorSetLayout, null);
                if (computeModuleCreated)
                    _vk.DestroyShaderModule(_device, computeModule, null);
                if (framebufferCreated)
                    _vk.DestroyFramebuffer(_device, framebuffer, null);
                if (renderPassCreated && !pipelineResourcesCached)
                    _vk.DestroyRenderPass(_device, renderPass, null);
                if (pipelineLayoutCreated && !pipelineResourcesCached)
                    _vk.DestroyPipelineLayout(_device, pipelineLayout, null);
                if (fragmentModuleCreated)
                    _vk.DestroyShaderModule(_device, fragmentModule, null);
                if (vertexModuleCreated)
                    _vk.DestroyShaderModule(_device, vertexModule, null);
                if (instanceBuffer is not null && !instanceBufferCached)
                    ReleaseBuffer(instanceBuffer);
                if (indexBuffer is not null && !indexBufferCached)
                    ReleaseBuffer(indexBuffer);
                if (vertexBuffer is not null && !vertexBufferCached)
                    ReleaseBuffer(vertexBuffer);
            }
        }
    }

    private static void ValidateFrameDrawRanges(
        VisualizerWorkloadBytes workload,
        IReadOnlyList<VisualizerFrameDrawRange> draws)
    {
        if (draws.Count == 0)
            throw new ArgumentException("A frame workload must contain at least one draw.", nameof(draws));

        for (var drawIndex = 0; drawIndex < draws.Count; drawIndex++)
        {
            var draw = draws[drawIndex];
            if (draw.CommandIndex != drawIndex)
                throw new ArgumentException("Frame draw ranges must retain contiguous source command order.", nameof(draws));
            if (draw.FirstIndex < 0 || draw.IndexCount <= 0 ||
                draw.FirstIndex > workload.IndexCount ||
                draw.IndexCount > workload.IndexCount - draw.FirstIndex)
                throw new ArgumentOutOfRangeException(nameof(draws), $"Frame draw {drawIndex} has an invalid index range.");
            if (draw.FirstInstance < 0 || draw.InstanceCount <= 0 ||
                draw.FirstInstance > workload.InstanceCount ||
                draw.InstanceCount > workload.InstanceCount - draw.FirstInstance)
                throw new ArgumentOutOfRangeException(nameof(draws), $"Frame draw {drawIndex} has an invalid instance range.");

            for (var index = draw.FirstIndex; index < draw.FirstIndex + draw.IndexCount; index++)
            {
                var byteOffset = checked(index * VisualizerWorkloadEncoder.IndexStrideBytes);
                var rawIndex = BinaryPrimitives.ReadUInt32LittleEndian(
                    workload.Indices.AsSpan(byteOffset, VisualizerWorkloadEncoder.IndexStrideBytes));
                var effectiveVertex = (long)rawIndex + draw.VertexOffset;
                if (effectiveVertex < 0 || effectiveVertex >= workload.VertexCount)
                    throw new ArgumentOutOfRangeException(nameof(draws),
                        $"Frame draw {drawIndex} index {index} resolves to vertex {effectiveVertex}, outside the packed vertex buffer.");
            }
        }
    }

    private static void WriteMatrixRows(Matrix4x4 matrix, float* destination)
    {
        destination[0] = matrix.M11; destination[1] = matrix.M12; destination[2] = matrix.M13; destination[3] = matrix.M14;
        destination[4] = matrix.M21; destination[5] = matrix.M22; destination[6] = matrix.M23; destination[7] = matrix.M24;
        destination[8] = matrix.M31; destination[9] = matrix.M32; destination[10] = matrix.M33; destination[11] = matrix.M34;
        destination[12] = matrix.M41; destination[13] = matrix.M42; destination[14] = matrix.M43; destination[15] = matrix.M44;
    }

    private ShaderModule CreateShaderModule(ReadOnlyMemory<byte> bytecode)
    {
        var words = MemoryMarshal.Cast<byte, uint>(bytecode.Span).ToArray();
        if (words.Length == 0 || words[0] != 0x07230203)
            throw new ArgumentException("Shader bytecode is not a valid SPIR-V module.", nameof(bytecode));
        fixed (uint* pWords = words)
        {
            var info = new ShaderModuleCreateInfo
            {
                SType = StructureType.ShaderModuleCreateInfo,
                CodeSize = checked((nuint)(words.Length * sizeof(uint))),
                PCode = pWords
            };
            var result = _vk.CreateShaderModule(_device, &info, null, out var module);
            if (result != Result.Success)
                throw new InvalidOperationException($"Vulkan shader-module creation failed: {result}.");
            return module;
        }
    }

    private static void ValidateSpirV(ReadOnlyMemory<byte> bytecode, string parameterName)
    {
        if (bytecode.IsEmpty || bytecode.Length % sizeof(uint) != 0 ||
            MemoryMarshal.Read<uint>(bytecode.Span) != 0x07230203)
            throw new ArgumentException("A non-empty, word-aligned SPIR-V module is required.", parameterName);
    }
}
