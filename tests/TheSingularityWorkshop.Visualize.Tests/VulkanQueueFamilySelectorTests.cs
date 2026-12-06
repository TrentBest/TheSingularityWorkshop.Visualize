using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanQueueFamilySelectorTests
{
    [Fact]
    public void Select_ReturnsFirstFamilyContainingEveryRequiredCapability()
    {
        var selected = VulkanQueueFamilySelector.Select(
        [
            QueueFlags.TransferBit,
            QueueFlags.GraphicsBit | QueueFlags.ComputeBit | QueueFlags.TransferBit,
            QueueFlags.GraphicsBit | QueueFlags.ComputeBit
        ],
        QueueFlags.GraphicsBit | QueueFlags.ComputeBit);

        Assert.Equal(1u, selected);
    }

    [Fact]
    public void Select_AllowsGraphicsOnlyWorkloadsOnGraphicsQueue()
    {
        var selected = VulkanQueueFamilySelector.Select(
        [
            QueueFlags.TransferBit,
            QueueFlags.GraphicsBit | QueueFlags.ComputeBit
        ],
        QueueFlags.GraphicsBit);

        Assert.Equal(1u, selected);
    }

    [Fact]
    public void Select_RejectsGraphicsOnlyQueueForComputeToRenderRequirement()
    {
        Assert.Throws<NotSupportedException>(() =>
            VulkanQueueFamilySelector.Select(
                [QueueFlags.GraphicsBit, QueueFlags.TransferBit],
                QueueFlags.GraphicsBit | QueueFlags.ComputeBit));
    }

    [Fact]
    public void Select_RejectsEmptyRequiredCapabilities()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            VulkanQueueFamilySelector.Select(
                [QueueFlags.GraphicsBit],
                0));
    }

    [Fact]
    public void Select_RejectsNullQueueCapabilities()
    {
        Assert.Throws<ArgumentNullException>(() =>
            VulkanQueueFamilySelector.Select(
                null!,
                QueueFlags.GraphicsBit));
    }
}
