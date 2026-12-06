using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>Selects a Vulkan queue family that satisfies every required capability.</summary>
public static class VulkanQueueFamilySelector
{
    /// <summary>
    /// Returns the first queue family whose flags contain all requested capabilities.
    /// </summary>
    /// <param name="queueCapabilities">Queue flags in physical-device family order.</param>
    /// <param name="requiredCapabilities">Every capability required by the workload.</param>
    /// <exception cref="ArgumentNullException">The queue capability collection is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">No required capability was specified.</exception>
    /// <exception cref="NotSupportedException">No queue family satisfies the complete requirement.</exception>
    public static uint Select(
        IReadOnlyList<QueueFlags> queueCapabilities,
        QueueFlags requiredCapabilities)
    {
        ArgumentNullException.ThrowIfNull(queueCapabilities);
        if (requiredCapabilities == 0)
            throw new ArgumentOutOfRangeException(
                nameof(requiredCapabilities),
                "At least one Vulkan queue capability must be required.");

        for (var index = 0; index < queueCapabilities.Count; index++)
        {
            if ((queueCapabilities[index] & requiredCapabilities) == requiredCapabilities)
                return checked((uint)index);
        }

        throw new NotSupportedException(
            $"No Vulkan queue family exposes all required capabilities: {requiredCapabilities}.");
    }
}
