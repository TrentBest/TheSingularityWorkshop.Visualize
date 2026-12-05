using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanOffscreenColorFormatSelectorTests
{
    [Fact]
    public void Select_PrefersRgbaWhenBothCandidatesAreSupported()
    {
        var selected = VulkanOffscreenColorFormatSelector.Select(
        [
            Support(Format.B8G8R8A8Unorm),
            Support(Format.R8G8B8A8Unorm)
        ]);

        Assert.Equal(Format.R8G8B8A8Unorm, selected);
    }

    [Fact]
    public void Select_FallsBackToBgraWhenRgbaIsUnavailable()
    {
        var selected = VulkanOffscreenColorFormatSelector.Select(
        [
            Support(Format.R8G8B8A8Unorm, FormatFeatureFlags.ColorAttachmentBit),
            Support(Format.B8G8R8A8Unorm)
        ]);

        Assert.Equal(Format.B8G8R8A8Unorm, selected);
    }

    [Theory]
    [InlineData(FormatFeatureFlags.ColorAttachmentBit)]
    [InlineData(FormatFeatureFlags.TransferSrcBit)]
    [InlineData(FormatFeatureFlags.TransferDstBit)]
    [InlineData(FormatFeatureFlags.SampledImageBit)]
    public void Select_RejectsCandidatesMissingEitherRequiredFeature(FormatFeatureFlags features)
    {
        Assert.Throws<NotSupportedException>(() =>
            VulkanOffscreenColorFormatSelector.Select(
                [Support(Format.R8G8B8A8Unorm, features)]));
    }

    [Fact]
    public void Select_RejectsNullCollection()
    {
        Assert.Throws<ArgumentNullException>(() =>
            VulkanOffscreenColorFormatSelector.Select(null!));
    }

    private static VulkanOffscreenColorFormatSupport Support(
        Format format,
        FormatFeatureFlags features = FormatFeatureFlags.ColorAttachmentBit | FormatFeatureFlags.TransferSrcBit | FormatFeatureFlags.TransferDstBit) =>
        new(format, features);
}
