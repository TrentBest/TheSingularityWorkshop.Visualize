using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

/// <summary>Selects a compatible Vulkan memory type without assuming a particular heap layout.</summary>
public static class VulkanMemoryTypeSelector
{
    /// <summary>
    /// Finds a memory type allowed by <paramref name="typeFilter"/> that contains every required
    /// property. Preferred properties are used when available, but are not mandatory.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The memory type filter is empty or the reported type count is invalid.</exception>
    /// <exception cref="InvalidOperationException">No compatible memory type satisfies the required properties.</exception>
    public static uint Find(
        PhysicalDeviceMemoryProperties memoryProperties,
        uint typeFilter,
        MemoryPropertyFlags requiredProperties,
        MemoryPropertyFlags preferredProperties = 0)
    {
        if (typeFilter == 0)
            throw new ArgumentOutOfRangeException(nameof(typeFilter), "At least one compatible memory type bit is required.");

        if (memoryProperties.MemoryTypeCount > 32)
            throw new ArgumentOutOfRangeException(nameof(memoryProperties), "Vulkan reported more than 32 memory types.");

        var validTypeMask = memoryProperties.MemoryTypeCount == 32
            ? uint.MaxValue
            : (1u << checked((int)memoryProperties.MemoryTypeCount)) - 1u;
        if ((typeFilter & ~validTypeMask) != 0)
            throw new ArgumentOutOfRangeException(nameof(typeFilter), "The memory type filter references an index outside the reported memory type count.");

        var preferred = requiredProperties | preferredProperties;
        for (uint i = 0; i < memoryProperties.MemoryTypeCount; i++)
        {
            if ((typeFilter & (1u << checked((int)i))) == 0)
                continue;

            var flags = memoryProperties.MemoryTypes[checked((int)i)].PropertyFlags;
            if ((flags & preferred) == preferred)
                return i;
        }

        for (uint i = 0; i < memoryProperties.MemoryTypeCount; i++)
        {
            if ((typeFilter & (1u << checked((int)i))) == 0)
                continue;

            var flags = memoryProperties.MemoryTypes[checked((int)i)].PropertyFlags;
            if ((flags & requiredProperties) == requiredProperties)
                return i;
        }

        throw new InvalidOperationException(
            $"No Vulkan memory type satisfies required properties '{requiredProperties}' for type filter 0x{typeFilter:x8}.");
    }
}
