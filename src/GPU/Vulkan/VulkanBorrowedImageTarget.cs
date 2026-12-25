using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// Describes one runtime-owned Vulkan image that a host has acquired and successfully waited
/// before lending it to Visualize for a bounded render operation.
/// </summary>
/// <remarks>
/// This descriptor does not transfer ownership of the image or its backing memory. The host supplies an <see cref="IVulkanBorrowedImageLease"/> that validates the exact live
/// acquisition immediately before use and invalidates it
/// on release, swapchain recreation, or session teardown. Visualize must never destroy or free
/// <see cref="Image"/>.
/// </remarks>
public sealed record VulkanBorrowedImageTarget(
    Image Image,
    Format Format,
    Extent2D Extent,
    ImageAspectFlags Aspect,
    uint BaseMipLevel,
    uint LevelCount,
    uint BaseArrayLayer,
    uint LayerCount,
    object SwapchainGeneration,
    uint ImageIndex,
    IVulkanBorrowedImageLease AcquisitionLease,
    uint QueueFamilyIndex,
    ImageLayout RuntimeLayout)
{
    /// <summary>
    /// Host-declared creation usage for the borrowed image. The host must populate this from
    /// the actual VkImageCreateInfo used by the runtime; Visualize cannot query image usage later.
    /// </summary>
    public ImageUsageFlags DeclaredUsage { get; init; }
    /// <summary>Validates descriptor facts that can be checked without issuing native Vulkan calls.</summary>
    public void Validate()
    {
        if (Image.Handle == 0)
            throw new ArgumentException("A non-zero runtime-owned Vulkan image is required.", nameof(Image));
        if (Format == Format.Undefined)
            throw new ArgumentException("A concrete Vulkan image format is required.", nameof(Format));
        if (Extent.Width == 0 || Extent.Height == 0)
            throw new ArgumentException("The borrowed image extent must be non-zero.", nameof(Extent));
        if (Aspect == 0)
            throw new ArgumentException("At least one image aspect is required.", nameof(Aspect));
        if (LevelCount == 0 || BaseMipLevel > uint.MaxValue - LevelCount)
            throw new ArgumentOutOfRangeException(nameof(LevelCount), "The mip-level range must be non-empty and non-overflowing.");
        if (LayerCount == 0 || BaseArrayLayer > uint.MaxValue - LayerCount)
            throw new ArgumentOutOfRangeException(nameof(LayerCount), "The array-layer range must be non-empty and non-overflowing.");
        ArgumentNullException.ThrowIfNull(SwapchainGeneration);
        ArgumentNullException.ThrowIfNull(AcquisitionLease);
        if (!AcquisitionLease.IsUsableFor(SwapchainGeneration, ImageIndex))
            throw new InvalidOperationException("The host lease does not prove this image is currently acquired, successfully waited, and unreleased.");
        if (RuntimeLayout == ImageLayout.Undefined)
            throw new ArgumentException("The host must declare a runtime-compatible current image layout.", nameof(RuntimeLayout));
    }

    /// <summary>
    /// Validates the explicit image-state contract required by Visualize's color render pass.
    /// </summary>
    /// <remarks>
    /// This is a fail-closed descriptor check, not a substitute for querying Vulkan format
    /// features or proving queue ownership. The host must supply those guarantees separately.
    /// </remarks>
    public void ValidateForColorAttachment()
    {
        Validate();
        if (Aspect != ImageAspectFlags.ColorBit)
            throw new ArgumentException("A color render target must select only the color aspect.", nameof(Aspect));
        if ((DeclaredUsage & ImageUsageFlags.ColorAttachmentBit) == 0)
            throw new ArgumentException(
                "The host must prove that the borrowed image was created with ColorAttachment usage.",
                nameof(DeclaredUsage));
        if (RuntimeLayout != ImageLayout.ColorAttachmentOptimal)
            throw new ArgumentException(
                "The host must prove ColorAttachmentOptimal before Visualize records a color render pass.",
                nameof(RuntimeLayout));
    }

    /// <summary>Validates that the target is compatible with the borrowed device queue family.</summary>
    public void ValidateFor(VulkanBorrowedDeviceContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Validate();
        Validate();
        if (QueueFamilyIndex != context.QueueFamilyIndex)
            throw new ArgumentException("The borrowed image queue family must match the OpenXR graphics-binding queue family.", nameof(QueueFamilyIndex));
    }
}
