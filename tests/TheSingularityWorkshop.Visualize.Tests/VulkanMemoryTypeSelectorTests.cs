using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanMemoryTypeSelectorTests
{
    [Fact]
    public void Find_PrefersRequestedPropertiesWhenAvailable()
    {
        var properties = CreateProperties(
            MemoryPropertyFlags.HostVisibleBit,
            MemoryPropertyFlags.DeviceLocalBit,
            MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.DeviceLocalBit);

        var selected = VulkanMemoryTypeSelector.Find(
            properties,
            typeFilter: 0b111,
            requiredProperties: MemoryPropertyFlags.HostVisibleBit,
            preferredProperties: MemoryPropertyFlags.DeviceLocalBit);

        Assert.Equal(2u, selected);
    }

    [Fact]
    public void Find_FallsBackToRequiredPropertiesWhenPreferredAreUnavailable()
    {
        var properties = CreateProperties(
            MemoryPropertyFlags.HostVisibleBit,
            MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCachedBit);

        var selected = VulkanMemoryTypeSelector.Find(
            properties,
            typeFilter: 0b11,
            requiredProperties: MemoryPropertyFlags.HostVisibleBit,
            preferredProperties: MemoryPropertyFlags.DeviceLocalBit);

        Assert.Equal(0u, selected);
    }

    [Fact]
    public void Find_RespectsCompatibilityBitMask()
    {
        var properties = CreateProperties(
            MemoryPropertyFlags.DeviceLocalBit,
            MemoryPropertyFlags.HostVisibleBit);

        var selected = VulkanMemoryTypeSelector.Find(
            properties,
            typeFilter: 0b10,
            requiredProperties: MemoryPropertyFlags.HostVisibleBit);

        Assert.Equal(1u, selected);
    }

    [Fact]
    public void Find_ThrowsWhenNoCompatibleTypeSatisfiesRequiredProperties()
    {
        var properties = CreateProperties(MemoryPropertyFlags.DeviceLocalBit);

        Assert.Throws<InvalidOperationException>(() =>
            VulkanMemoryTypeSelector.Find(
                properties,
                typeFilter: 0b1,
                requiredProperties: MemoryPropertyFlags.HostVisibleBit));
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(0x80000000u)]
    public void Find_RejectsEmptyOrOutOfRangeTypeMask(uint typeFilter)
    {
        var properties = CreateProperties(MemoryPropertyFlags.DeviceLocalBit);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            VulkanMemoryTypeSelector.Find(properties, typeFilter, requiredProperties: 0));
    }

    private static PhysicalDeviceMemoryProperties CreateProperties(params MemoryPropertyFlags[] flags)
    {
        var properties = new PhysicalDeviceMemoryProperties
        {
            MemoryTypeCount = checked((uint)flags.Length)
        };

        for (var i = 0; i < flags.Length; i++)
            properties.MemoryTypes[i] = new MemoryType(flags[i], heapIndex: 0);

        return properties;
    }
}
