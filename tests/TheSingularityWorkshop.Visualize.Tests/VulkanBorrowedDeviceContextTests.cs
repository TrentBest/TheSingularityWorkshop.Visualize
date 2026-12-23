using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanBorrowedDeviceContextTests
{
    [Fact]
    public void Validate_RejectsMissingVulkanDispatchBeforeNativeCalls()
    {
        var context = new VulkanBorrowedDeviceContext(
            null!,
            default,
            default,
            default,
            default,
            QueueFamilyIndex: 0,
            QueueSynchronization: new object());

        Assert.Throws<ArgumentNullException>(context.Validate);
    }

    [Fact]
    public void CreateBorrowedAsync_RejectsNullContext()
    {
        Assert.Throws<ArgumentNullException>(() =>
            VulkanGpuDevice.CreateBorrowedAsync(null!));
    }

    [Fact]
    public void Context_PreservesTheHostQueueSynchronizationGate()
    {
        var gate = new object();
        var context = new VulkanBorrowedDeviceContext(
            null!,
            default,
            default,
            default,
            default,
            QueueFamilyIndex: 0,
            QueueSynchronization: gate);

        Assert.Same(gate, context.QueueSynchronization);
    }
}
