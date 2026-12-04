using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanBufferUsageMapperTests
{
    [Theory]
    [InlineData(GpuBufferUsage.Vertex, BufferUsageFlags.VertexBufferBit)]
    [InlineData(GpuBufferUsage.Index, BufferUsageFlags.IndexBufferBit)]
    [InlineData(GpuBufferUsage.ShaderRead, BufferUsageFlags.StorageBufferBit)]
    [InlineData(GpuBufferUsage.ShaderWrite, BufferUsageFlags.StorageBufferBit)]
    [InlineData(GpuBufferUsage.TransferDestination, BufferUsageFlags.TransferDstBit)]
    [InlineData(GpuBufferUsage.TransferSource, BufferUsageFlags.TransferSrcBit)]
    [InlineData(GpuBufferUsage.Indirect, BufferUsageFlags.IndirectBufferBit)]
    public void Map_TranslatesIndividualUsage(GpuBufferUsage usage, BufferUsageFlags expected)
    {
        Assert.Equal(expected, VulkanBufferUsageMapper.Map(usage));
    }

    [Fact]
    public void Map_CombinesUsageWithoutDroppingFlags()
    {
        var usage = GpuBufferUsage.Vertex | GpuBufferUsage.Index |
                    GpuBufferUsage.ShaderRead | GpuBufferUsage.TransferDestination |
                    GpuBufferUsage.TransferSource | GpuBufferUsage.Indirect;

        var expected = BufferUsageFlags.VertexBufferBit |
                       BufferUsageFlags.IndexBufferBit |
                       BufferUsageFlags.StorageBufferBit |
                       BufferUsageFlags.TransferDstBit |
                       BufferUsageFlags.TransferSrcBit |
                       BufferUsageFlags.IndirectBufferBit;

        Assert.Equal(expected, VulkanBufferUsageMapper.Map(usage));
    }

    [Theory]
    [InlineData(GpuBufferUsage.None)]
    [InlineData((GpuBufferUsage)int.MinValue)]
    public void Map_RejectsEmptyOrUnknownUsage(GpuBufferUsage usage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VulkanBufferUsageMapper.Map(usage));
    }
}
