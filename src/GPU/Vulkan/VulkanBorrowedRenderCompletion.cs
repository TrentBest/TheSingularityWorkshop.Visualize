namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// Confirms that Visualize submitted and fence-completed one borrowed swapchain image render.
/// </summary>
/// <remarks>
/// Successful creation is the completion handoff: the host may release the matching OpenXR image.
/// It does not transfer ownership of the image or the swapchain generation.
/// </remarks>
public readonly record struct VulkanBorrowedRenderCompletion(
    object SwapchainGeneration,
    uint ImageIndex);
