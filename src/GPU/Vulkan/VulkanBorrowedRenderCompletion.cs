namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// Confirms that Visualize submitted and fence-completed one borrowed swapchain image render.
/// </summary>
/// <remarks>
/// Successful creation is the completion handoff: the host may release the matching OpenXR image.
/// It does not transfer ownership of the image or the swapchain generation.
/// </remarks>
/// <param name="SwapchainGeneration">The opaque host generation identity that was rendered.</param>
/// <param name="ImageIndex">The acquired runtime image index that was rendered.</param>
public readonly record struct VulkanBorrowedRenderCompletion(
    object SwapchainGeneration,
    uint ImageIndex);
