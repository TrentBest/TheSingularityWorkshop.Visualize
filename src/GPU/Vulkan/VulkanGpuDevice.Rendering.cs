using System.Runtime.InteropServices;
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
    /// depth attachment with LESS comparison, no descriptors, and a caller-supplied reproducible
    /// SPIR-V pair. The workload encoder
    /// compacts the requested FirstInstance range, so the Vulkan draw's firstInstance is zero.
    /// </remarks>
    public ValueTask<byte[]> RenderIndexedAsync(
        VulkanOffscreenImage image,
        VisualizerWorkloadBytes workload,
        ReadOnlyMemory<byte> vertexShaderSpirV,
        ReadOnlyMemory<byte> fragmentShaderSpirV,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(image);
            ArgumentNullException.ThrowIfNull(workload);
            if (!ReferenceEquals(image.Owner, this) || image.IsDisposed)
                throw new ArgumentException("The image is not a live resource owned by this Vulkan device.", nameof(image));
            if (image.CurrentLayout != ImageLayout.ColorAttachmentOptimal)
                throw new InvalidOperationException("The offscreen image must be in ColorAttachmentOptimal before rendering.");
            if (workload.VertexCount < 3 || workload.IndexCount < 3)
                throw new ArgumentException("An indexed triangle requires at least three vertices and three indices.", nameof(workload));
            if (workload.Vertices.Length % VisualizerWorkloadEncoder.VertexStrideBytes != 0 ||
                workload.Indices.Length % VisualizerWorkloadEncoder.IndexStrideBytes != 0)
                throw new ArgumentException("The Visualize array-first vertex/index byte lengths are invalid.", nameof(workload));
            if (workload.Instances.Length == 0 ||
                workload.Instances.Length % VisualizerWorkloadEncoder.InstanceStrideBytes != 0 ||
                workload.InstanceCount <= 0)
                throw new ArgumentException("The Visualize instance byte array is invalid or empty.", nameof(workload));
            ValidateSpirV(vertexShaderSpirV, nameof(vertexShaderSpirV));
            ValidateSpirV(fragmentShaderSpirV, nameof(fragmentShaderSpirV));
            cancellationToken.ThrowIfCancellationRequested();

            VulkanGpuBuffer? vertexBuffer = null;
            VulkanGpuBuffer? indexBuffer = null;
            VulkanGpuBuffer? instanceBuffer = null;
            ShaderModule vertexModule = default;
            ShaderModule fragmentModule = default;
            PipelineLayout pipelineLayout = default;
            RenderPass renderPass = default;
            Framebuffer framebuffer = default;
            Pipeline pipeline = default;
            CommandBuffer commandBuffer = default;
            Fence fence = default;
            var vertexModuleCreated = false;
            var fragmentModuleCreated = false;
            var pipelineLayoutCreated = false;
            var renderPassCreated = false;
            var framebufferCreated = false;
            var pipelineCreated = false;
            var commandAllocated = false;
            var submitted = false;
            var completed = false;

            try
            {
                vertexBuffer = AllocateBuffer(
                    new GpuBufferDescriptor(
                        checked((ulong)workload.Vertices.Length),
                        GpuBufferUsage.Vertex | GpuBufferUsage.TransferDestination,
                        "Vulkan indexed triangle vertices"),
                    0,
                    MemoryPropertyFlags.DeviceLocalBit,
                    cancellationToken);
                indexBuffer = AllocateBuffer(
                    new GpuBufferDescriptor(
                        checked((ulong)workload.Indices.Length),
                        GpuBufferUsage.Index | GpuBufferUsage.TransferDestination,
                        "Vulkan indexed draw indices"),
                    0,
                    MemoryPropertyFlags.DeviceLocalBit,
                    cancellationToken);
                instanceBuffer = AllocateBuffer(
                    new GpuBufferDescriptor(
                        checked((ulong)workload.Instances.Length),
                        GpuBufferUsage.Vertex | GpuBufferUsage.TransferDestination,
                        "Vulkan indexed draw instances"),
                    0,
                    MemoryPropertyFlags.DeviceLocalBit,
                    cancellationToken);

                UploadAsync(vertexBuffer, workload.Vertices, 0, cancellationToken).GetAwaiter().GetResult();
                UploadAsync(indexBuffer, workload.Indices, 0, cancellationToken).GetAwaiter().GetResult();
                UploadAsync(instanceBuffer, workload.Instances, 0, cancellationToken).GetAwaiter().GetResult();
                cancellationToken.ThrowIfCancellationRequested();

                vertexModule = CreateShaderModule(vertexShaderSpirV);
                vertexModuleCreated = true;
                fragmentModule = CreateShaderModule(fragmentShaderSpirV);
                fragmentModuleCreated = true;

                var layoutInfo = new PipelineLayoutCreateInfo
                {
                    SType = StructureType.PipelineLayoutCreateInfo
                };
                var layoutResult = _vk.CreatePipelineLayout(_device, &layoutInfo, null, out pipelineLayout);
                if (layoutResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan graphics pipeline-layout creation failed: {layoutResult}.");
                pipelineLayoutCreated = true;

                var attachment = new AttachmentDescription
                {
                    Format = image.Format,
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
                    Format = image.DepthFormat,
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

                var imageViews = stackalloc ImageView[2];
                imageViews[0] = image.NativeView;
                imageViews[1] = image.NativeDepthView;
                var framebufferInfo = new FramebufferCreateInfo
                {
                    SType = StructureType.FramebufferCreateInfo,
                    RenderPass = renderPass,
                    AttachmentCount = 2,
                    PAttachments = imageViews,
                    Width = image.Width,
                    Height = image.Height,
                    Layers = 1
                };
                var framebufferResult = _vk.CreateFramebuffer(_device, &framebufferInfo, null, out framebuffer);
                if (framebufferResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan offscreen framebuffer creation failed: {framebufferResult}.");
                framebufferCreated = true;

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
                        Width = image.Width,
                        Height = image.Height,
                        MinDepth = 0,
                        MaxDepth = 1
                    };
                    var scissor = new Rect2D
                    {
                        Offset = new Offset2D(0, 0),
                        Extent = new Extent2D(image.Width, image.Height)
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
                    Extent = new Extent2D(image.Width, image.Height)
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
                _vk.CmdDrawIndexed(
                    commandBuffer,
                    checked((uint)workload.IndexCount),
                    checked((uint)workload.InstanceCount),
                    0,
                    0,
                    0);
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
                var submitResult = _vk.QueueSubmit(_graphicsQueue, 1, &submitInfo, fence);
                if (submitResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw queue submission failed: {submitResult}.");
                submitted = true;
                var waitResult = _vk.WaitForFences(_device, 1, &fence, true, ulong.MaxValue);
                if (waitResult != Result.Success)
                    throw new InvalidOperationException($"Vulkan indexed-draw fence wait failed: {waitResult}.");
                completed = true;

                TransitionOffscreenImageLayoutAsync(image, ImageLayout.TransferSrcOptimal).GetAwaiter().GetResult();
                return ValueTask.FromResult(ReadbackOffscreenImageAsync(image, cancellationToken).GetAwaiter().GetResult());
            }
            finally
            {
                if (submitted && !completed)
                    _vk.DeviceWaitIdle(_device);
                if (fence.Handle != 0)
                    _vk.DestroyFence(_device, fence, null);
                if (commandAllocated)
                    _vk.FreeCommandBuffers(_device, _commandPool, 1, &commandBuffer);
                if (pipelineCreated)
                    _vk.DestroyPipeline(_device, pipeline, null);
                if (framebufferCreated)
                    _vk.DestroyFramebuffer(_device, framebuffer, null);
                if (renderPassCreated)
                    _vk.DestroyRenderPass(_device, renderPass, null);
                if (pipelineLayoutCreated)
                    _vk.DestroyPipelineLayout(_device, pipelineLayout, null);
                if (fragmentModuleCreated)
                    _vk.DestroyShaderModule(_device, fragmentModule, null);
                if (vertexModuleCreated)
                    _vk.DestroyShaderModule(_device, vertexModule, null);
                if (instanceBuffer is not null)
                    ReleaseBuffer(instanceBuffer);
                if (indexBuffer is not null)
                    ReleaseBuffer(indexBuffer);
                if (vertexBuffer is not null)
                    ReleaseBuffer(vertexBuffer);
            }
        }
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
