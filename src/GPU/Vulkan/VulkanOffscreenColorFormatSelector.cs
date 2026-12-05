using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>Describes optimal-tiling features reported for one Vulkan image format.</summary>
public readonly record struct VulkanOffscreenColorFormatSupport(
    Format Format,
    FormatFeatureFlags OptimalTilingFeatures);

/// <summary>Selects a portable offscreen color format from queried Vulkan format capabilities.</summary>
public static class VulkanOffscreenColorFormatSelector
{
    private const FormatFeatureFlags RequiredFeatures =
        FormatFeatureFlags.ColorAttachmentBit | FormatFeatureFlags.TransferSrcBit | FormatFeatureFlags.TransferDstBit;

    private static readonly Format[] PreferredFormats =
    [
        Format.R8G8B8A8Unorm,
        Format.B8G8R8A8Unorm
    ];

    /// <summary>
    /// Selects the first preferred format whose optimal tiling supports color attachment rendering,
    /// transfer-destination clearing, and transfer-source readback.
    /// </summary>
    /// <param name="supportedFormats">Formats and optimal-tiling feature flags queried from the physical device.</param>
    /// <returns>A supported format in deterministic preference order.</returns>
    /// <exception cref="ArgumentNullException">The format collection is null.</exception>
    /// <exception cref="NotSupportedException">No preferred format supports both required operations.</exception>
    public static Format Select(IEnumerable<VulkanOffscreenColorFormatSupport> supportedFormats)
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
            "The Vulkan device exposes no preferred offscreen color format supporting color attachment, transfer-destination, and transfer-source usage.");
    }
}
