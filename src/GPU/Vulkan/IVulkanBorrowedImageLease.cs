namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>
/// Host-owned proof that one runtime swapchain image is currently acquired, successfully waited,
/// and not yet released.
/// </summary>
/// <remarks>
/// Implementations remain owned by the OpenXR host. <see cref="IsUsableFor"/> must validate the
/// exact swapchain-generation identity and image index against the host's live acquisition state
/// each time it is called. It must return false after release, generation invalidation, or session
/// teardown. Visualize does not call OpenXR and does not retain this lease beyond the bounded use.
/// </remarks>
public interface IVulkanBorrowedImageLease
{
    /// <summary>Returns true only while the exact image is acquired, successfully waited, and unreleased.</summary>
    bool IsUsableFor(object swapchainGeneration, uint imageIndex);
}
