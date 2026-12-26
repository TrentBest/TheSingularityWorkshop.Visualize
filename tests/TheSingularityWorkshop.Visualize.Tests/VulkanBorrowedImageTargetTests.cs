using Silk.NET.Vulkan;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class VulkanBorrowedImageTargetTests
{
    [Fact]
    public void Validate_AcceptsACompleteRuntimeOwnedImageDescriptor()
    {
        var target = CreateTarget();

        target.Validate();

        Assert.Equal(128u, target.Extent.Width);
        Assert.Equal(2u, target.QueueFamilyIndex);
    }

    [Fact]
    public void ValidateForColorAttachment_AcceptsOnlyTheDeclaredColorAttachmentState()
    {
        var target = CreateTarget();

        target.ValidateForColorAttachment();

        Assert.Throws<ArgumentException>(() =>
            (target with { Aspect = ImageAspectFlags.DepthBit }).ValidateForColorAttachment());
        Assert.Throws<ArgumentException>(() =>
            (target with { Aspect = ImageAspectFlags.ColorBit | ImageAspectFlags.DepthBit }).ValidateForColorAttachment());
        Assert.Throws<ArgumentException>(() =>
            (target with { RuntimeLayout = ImageLayout.General }).ValidateForColorAttachment());
        Assert.Throws<ArgumentException>(() =>
            (target with { RuntimeLayout = ImageLayout.TransferSrcOptimal }).ValidateForColorAttachment());
        Assert.Throws<ArgumentException>(() =>
            (target with { DeclaredUsage = ImageUsageFlags.SampledBit }).ValidateForColorAttachment());
    }

    [Fact]
    public void Validate_RejectsNullImageHandle()
    {
        var target = CreateTarget() with { Image = default };

        Assert.Throws<ArgumentException>(target.Validate);
    }

    [Fact]
    public void Validate_RejectsUndefinedFormatAndZeroExtent()
    {
        Assert.Throws<ArgumentException>(() =>
            (CreateTarget() with { Format = Format.Undefined }).Validate());
        Assert.Throws<ArgumentException>(() =>
            (CreateTarget() with { Extent = new Extent2D(0, 128) }).Validate());
    }

    [Fact]
    public void Validate_RejectsEmptyOrOverflowingSubresourceRanges()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            (CreateTarget() with { LevelCount = 0 }).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            (CreateTarget() with { BaseMipLevel = uint.MaxValue, LevelCount = 2 }).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            (CreateTarget() with { LayerCount = 0 }).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            (CreateTarget() with { BaseArrayLayer = uint.MaxValue, LayerCount = 2 }).Validate());
    }

    [Fact]
    public void Validate_RejectsAReleasedOrMismatchedHostLease()
    {
        var released = new TestLease(isUsable: false);
        Assert.Throws<InvalidOperationException>(() =>
            (CreateTarget() with { AcquisitionLease = released }).Validate());

        var wrongImage = new TestLease(isUsable: true, expectedImageIndex: 1);
        Assert.Throws<InvalidOperationException>(() =>
            (CreateTarget() with { AcquisitionLease = wrongImage }).Validate());

        var target = CreateTarget();
        var wrongGeneration = new TestLease(isUsable: true, expectedGeneration: new object());
        Assert.Throws<InvalidOperationException>(() =>
            (target with { AcquisitionLease = wrongGeneration }).Validate());
    }

    [Fact]
    public void Validate_RechecksTheRuntimeLeaseAfterInitialAcquisition()
    {
        var lease = new TestLease(isUsable: true);
        var target = CreateTarget() with { AcquisitionLease = lease };

        target.Validate();
        lease.IsUsable = false;

        Assert.Throws<InvalidOperationException>(target.Validate);
    }

    [Fact]
    public void Validate_RejectsMissingLeaseGenerationAndUndefinedRuntimeLayout()
    {
        Assert.Throws<ArgumentNullException>(() =>
            (CreateTarget() with { SwapchainGeneration = null! }).Validate());
        Assert.Throws<ArgumentNullException>(() =>
            (CreateTarget() with { AcquisitionLease = null! }).Validate());
        Assert.Throws<ArgumentException>(() =>
            (CreateTarget() with { RuntimeLayout = ImageLayout.Undefined }).Validate());
    }

    private sealed class TestLease(
        bool isUsable,
        uint expectedImageIndex = 0,
        object? expectedGeneration = null) : IVulkanBorrowedImageLease
    {
        public bool IsUsable { get; set; } = isUsable;

        public bool IsUsableFor(object swapchainGeneration, uint imageIndex) =>
            IsUsable &&
            imageIndex == expectedImageIndex &&
            (expectedGeneration is null || ReferenceEquals(swapchainGeneration, expectedGeneration));
    }

    private static VulkanBorrowedImageTarget CreateTarget()
    {
        var generation = new object();
        return new VulkanBorrowedImageTarget(
            new Image { Handle = 1 },
            Format.R8G8B8A8Unorm,
            new Extent2D(128, 128),
            ImageAspectFlags.ColorBit,
            BaseMipLevel: 0,
            LevelCount: 1,
            BaseArrayLayer: 0,
            LayerCount: 1,
            SwapchainGeneration: generation,
            ImageIndex: 0,
            AcquisitionLease: new TestLease(isUsable: true, expectedGeneration: generation),
            QueueFamilyIndex: 2,
            RuntimeLayout: ImageLayout.ColorAttachmentOptimal)
        {
            DeclaredUsage = ImageUsageFlags.ColorAttachmentBit
        };
    }
}
