using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

public sealed unsafe partial class VulkanGpuDevice
{
    private readonly Dictionary<VulkanGraphicsPipelineKey, VulkanGraphicsPipelineResources> _graphicsPipelineCache = [];
    private readonly Dictionary<VulkanStaticBufferKey, VulkanGpuBuffer> _staticBufferCache = [];
    private readonly Queue<VulkanStaticBufferKey> _staticBufferCacheOrder = [];
    private const int MaximumStaticBufferCacheEntries = 32;
    private const int MaximumStaticBufferCacheEntryBytes = 64 * 1024;

    private VulkanGpuBuffer GetOrCreateStaticBuffer(
        ReadOnlyMemory<byte> data,
        GpuBufferUsage usage,
        string name,
        CancellationToken cancellationToken)
    {
        var descriptor = new GpuBufferDescriptor(checked((ulong)data.Length), usage, name);
        if (data.Length > MaximumStaticBufferCacheEntryBytes)
        {
            var uncached = AllocateBuffer(descriptor, 0, MemoryPropertyFlags.DeviceLocalBit, cancellationToken);
            try
            {
                UploadAsync(uncached, data, 0, cancellationToken).GetAwaiter().GetResult();
                return uncached;
            }
            catch
            {
                ReleaseBuffer(uncached);
                throw;
            }
        }

        var key = new VulkanStaticBufferKey(
            usage,
            data.Length,
            name,
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data.Span)));
        if (_staticBufferCache.TryGetValue(key, out var cached) && !cached.IsDisposed)
        {
            return cached;
        }

        var buffer = AllocateBuffer(descriptor, 0, MemoryPropertyFlags.DeviceLocalBit, cancellationToken);
        try
        {
            UploadAsync(buffer, data, 0, cancellationToken).GetAwaiter().GetResult();
            _staticBufferCache[key] = buffer;
            _staticBufferCacheOrder.Enqueue(key);
            while (_staticBufferCache.Count > MaximumStaticBufferCacheEntries)
            {
                var expiredKey = _staticBufferCacheOrder.Dequeue();
                if (_staticBufferCache.Remove(expiredKey, out var expiredBuffer))
                {
                    ReleaseBuffer(expiredBuffer);
                }
            }

            return buffer;
        }
        catch
        {
            ReleaseBuffer(buffer);
            throw;
        }
    }

    private void DisposeStaticBufferCache()
    {
        _staticBufferCache.Clear();
        _staticBufferCacheOrder.Clear();
    }

    private void DisposeGraphicsPipelineCache()
    {
        foreach (var resources in _graphicsPipelineCache.Values)
        {
            _vk.DestroyPipeline(_device, resources.Pipeline, null);
            _vk.DestroyPipelineLayout(_device, resources.PipelineLayout, null);
            _vk.DestroyRenderPass(_device, resources.RenderPass, null);
        }

        _graphicsPipelineCache.Clear();
    }
}

internal readonly record struct VulkanStaticBufferKey(
    GpuBufferUsage Usage,
    int ByteLength,
    string Name,
    string ContentHash);

internal readonly record struct VulkanGraphicsPipelineKey(
    Format ColorFormat,
    Format DepthFormat,
    uint Width,
    uint Height,
    string VertexShaderHash,
    string FragmentShaderHash);

internal readonly record struct VulkanGraphicsPipelineResources(
    Pipeline Pipeline,
    PipelineLayout PipelineLayout,
    RenderPass RenderPass);
