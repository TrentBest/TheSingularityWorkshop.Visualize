using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanOffscreenDepthFormatSelectorTests
{
    [Fact]
    public void Select_PrefersD32WhenBothCandidatesAreSupported()
    {
        var selected = VulkanOffscreenDepthFormatSelector.Select(
        [
            Support(Format.D16Unorm),
            Support(Format.D32Sfloat)
        ]);

        Assert.Equal(Format.D32Sfloat, selected);
    }

    [Fact]
    public void Select_FallsBackToD16WhenD32IsUnavailable()
    {
        var selected = VulkanOffscreenDepthFormatSelector.Select(
        [
            Support(Format.D32Sfloat, FormatFeatureFlags.SampledImageBit),
            Support(Format.D16Unorm)
        ]);

        Assert.Equal(Format.D16Unorm, selected);
    }

    [Theory]
    [InlineData(FormatFeatureFlags.ColorAttachmentBit)]
    [InlineData(FormatFeatureFlags.SampledImageBit)]
    [InlineData(FormatFeatureFlags.TransferSrcBit)]
    public void Select_RejectsCandidatesWithoutDepthAttachmentSupport(FormatFeatureFlags features)
    {
        Assert.Throws<NotSupportedException>(() =>
            VulkanOffscreenDepthFormatSelector.Select(
                [Support(Format.D32Sfloat, features)]));
    }

    [Fact]
    public void Select_RejectsNullCollection()
    {
        Assert.Throws<ArgumentNullException>(() =>
            VulkanOffscreenDepthFormatSelector.Select(null!));
    }

    private static VulkanOffscreenDepthFormatSupport Support(
        Format format,
        FormatFeatureFlags features = FormatFeatureFlags.DepthStencilAttachmentBit) =>
        new(format, features);
}
