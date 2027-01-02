using Silk.NET.Vulkan;

namespace TheSingularityWorkshop.Visualize.GPU.Vulkan;

public sealed unsafe partial class VulkanGpuDevice
{
    private readonly Dictionary<VulkanGraphicsPipelineKey, VulkanGraphicsPipelineResources> _graphicsPipelineCache = [];

    private void DisposeGraphicsPipelineCache()
    {
        foreach (var resources in _graphicsPipelineCache.Values)
        {
            _vk.DestroyPipeline(_device, resources.Pipeline, null);
            _vk.DestroyPipelineLayout(_device, resources.PipelineLayout, null);
            _vk.DestroyRenderPass(_device, resources.RenderPass, null);
        }

        _graphicsPipelineCache.Clear();
    }
}

internal readonly record struct VulkanGraphicsPipelineKey(
    Format ColorFormat,
    Format DepthFormat,
    uint Width,
    uint Height,
    string VertexShaderHash,
    string FragmentShaderHash);

internal readonly record struct VulkanGraphicsPipelineResources(
    Pipeline Pipeline,
    PipelineLayout PipelineLayout,
    RenderPass RenderPass);
