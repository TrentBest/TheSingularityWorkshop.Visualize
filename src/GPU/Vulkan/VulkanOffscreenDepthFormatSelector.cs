using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>Describes optimal-tiling depth-attachment support reported for one Vulkan format.</summary>
public readonly record struct VulkanOffscreenDepthFormatSupport(
    Format Format,
    FormatFeatureFlags OptimalTilingFeatures);

/// <summary>Selects a deterministic depth-only format for an offscreen Vulkan render target.</summary>
/// <remarks>
/// This selector establishes format capability policy only. It does not create a depth image,
/// image view, render-pass attachment, or depth-enabled graphics pipeline.
/// </remarks>
public static class VulkanOffscreenDepthFormatSelector
{
    private const FormatFeatureFlags RequiredFeatures = FormatFeatureFlags.DepthStencilAttachmentBit;

    private static readonly Format[] PreferredFormats =
    [
        Format.D32Sfloat,
        Format.D16Unorm
    ];

    /// <summary>Selects the first preferred format supporting optimal-tiling depth/stencil attachment use.</summary>
    /// <param name="supportedFormats">Formats and optimal-tiling feature flags queried from the physical device.</param>
    /// <returns>A supported depth format in deterministic preference order.</returns>
    /// <exception cref="ArgumentNullException">The format collection is null.</exception>
    /// <exception cref="NotSupportedException">No preferred format supports depth/stencil attachment use.</exception>
    public static Format Select(IEnumerable<VulkanOffscreenDepthFormatSupport> supportedFormats)
    {
        ArgumentNullException.ThrowIfNull(supportedFormats);

        var available = supportedFormats.ToDictionary(
            item => item.Format,
            item => item.OptimalTilingFeatures);

        foreach (var format in PreferredFormats)
        {
            if (available.TryGetValue(format, out var features) &&
                (features & RequiredFeatures) == RequiredFeatures)
                return format;
        }

        throw new NotSupportedException(
            "The Vulkan device exposes no preferred offscreen depth format supporting depth/stencil attachment use.");
    }
}
