using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>Translates API-neutral buffer usage into Vulkan buffer creation flags.</summary>
public static class VulkanBufferUsageMapper
{
    /// <summary>Maps every declared Visualize buffer usage to its Vulkan equivalent.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The usage is empty or contains unknown bits.</exception>
    public static BufferUsageFlags Map(GpuBufferUsage usage)
    {
        const GpuBufferUsage known =
            GpuBufferUsage.Vertex |
            GpuBufferUsage.Index |
            GpuBufferUsage.ShaderRead |
            GpuBufferUsage.ShaderWrite |
            GpuBufferUsage.TransferDestination |
            GpuBufferUsage.TransferSource |
            GpuBufferUsage.Indirect;

        if (usage == GpuBufferUsage.None || (usage & ~known) != 0)
            throw new ArgumentOutOfRangeException(nameof(usage), usage, "A non-empty set of known GPU buffer usages is required.");

        var result = BufferUsageFlags(0);
        if ((usage & GpuBufferUsage.Vertex) != 0)
            result |= BufferUsageFlags.VertexBufferBit;
        if ((usage & GpuBufferUsage.Index) != 0)
            result |= BufferUsageFlags.IndexBufferBit;
        if ((usage & (GpuBufferUsage.ShaderRead | GpuBufferUsage.ShaderWrite)) != 0)
            result |= BufferUsageFlags.StorageBufferBit;
        if ((usage & GpuBufferUsage.TransferDestination) != 0)
            result |= BufferUsageFlags.TransferDstBit;
        if ((usage & GpuBufferUsage.TransferSource) != 0)
            result |= BufferUsageFlags.TransferSrcBit;
        if ((usage & GpuBufferUsage.Indirect) != 0)
            result |= BufferUsageFlags.IndirectBufferBit;

        return result;
    }
}
