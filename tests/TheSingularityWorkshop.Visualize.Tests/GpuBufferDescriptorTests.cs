using TheSingularityWorkshop.Visualize.GPU;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class GpuBufferDescriptorTests
{
    [Fact]
    public void Validate_AcceptsPositiveSizeAndKnownUsage()
    {
        var descriptor = new GpuBufferDescriptor(256, GpuBufferUsage.Vertex | GpuBufferUsage.TransferDestination);
        descriptor.Validate();
    }

    [Fact]
    public void Validate_AcceptsEveryDeclaredUsageFlag()
    {
        var descriptor = new GpuBufferDescriptor(
            4096,
            GpuBufferUsage.Vertex | GpuBufferUsage.Index | GpuBufferUsage.ShaderRead |
            GpuBufferUsage.ShaderWrite | GpuBufferUsage.TransferDestination |
            GpuBufferUsage.TransferSource | GpuBufferUsage.Indirect);
        descriptor.Validate();
    }

    [Theory]
    [InlineData(0)]
    public void Validate_RejectsZeroSize(ulong sizeInBytes)
    {
        var descriptor = new GpuBufferDescriptor(sizeInBytes, GpuBufferUsage.Vertex);
        Assert.Throws<ArgumentOutOfRangeException>(descriptor.Validate);
    }

    [Fact]
    public void Validate_RejectsNoUsage()
    {
        var descriptor = new GpuBufferDescriptor(16, GpuBufferUsage.None);
        Assert.Throws<ArgumentOutOfRangeException>(descriptor.Validate);
    }

    [Fact]
    public void Validate_RejectsUnknownUsageBits()
    {
        var descriptor = new GpuBufferDescriptor(16, (GpuBufferUsage)int.MinValue);
        Assert.Throws<ArgumentOutOfRangeException>(descriptor.Validate);
    }

    [Fact]
    public void ValidateUploadRange_AcceptsExactFitAndZeroLengthAtEnd()
    {
        var descriptor = new GpuBufferDescriptor(16, GpuBufferUsage.TransferDestination);
        descriptor.ValidateUploadRange(destinationOffset: 8, uploadSizeInBytes: 8);
        descriptor.ValidateUploadRange(destinationOffset: 16, uploadSizeInBytes: 0);
    }

    [Fact]
    public void ValidateUploadRange_RejectsOffsetPastEnd()
    {
        var descriptor = new GpuBufferDescriptor(16, GpuBufferUsage.TransferDestination);
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => descriptor.ValidateUploadRange(destinationOffset: 17, uploadSizeInBytes: 0));
        Assert.Equal("destinationOffset", error.ParamName);
    }

    [Fact]
    public void ValidateUploadRange_RejectsLengthPastEnd()
    {
        var descriptor = new GpuBufferDescriptor(16, GpuBufferUsage.TransferDestination);
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => descriptor.ValidateUploadRange(destinationOffset: 8, uploadSizeInBytes: 9));
        Assert.Equal("uploadSizeInBytes", error.ParamName);
    }

    [Fact]
    public void ValidateUploadRange_RejectsOverflowingRangeWithoutAddingOffsetAndLength()
    {
        var descriptor = new GpuBufferDescriptor(ulong.MaxValue, GpuBufferUsage.TransferDestination);
        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => descriptor.ValidateUploadRange(destinationOffset: ulong.MaxValue - 3, uploadSizeInBytes: 4));
        Assert.Equal("uploadSizeInBytes", error.ParamName);
    }

    [Fact]
    public void ValidateUploadRange_ValidatesDescriptorBeforeCheckingRange()
    {
        var descriptor = new GpuBufferDescriptor(0, GpuBufferUsage.TransferDestination);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => descriptor.ValidateUploadRange(destinationOffset: 0, uploadSizeInBytes: 0));
    }

    [Fact]
    public void ValidateReadbackRange_AcceptsExactFitAndZeroLengthAtEnd()
    {
        var descriptor = new GpuBufferDescriptor(16, GpuBufferUsage.TransferSource);
        descriptor.ValidateReadbackRange(8, 8);
        descriptor.ValidateReadbackRange(16, 0);
    }

    [Fact]
    public void ValidateReadbackRange_RejectsMissingTransferSourceUsage()
    {
        var descriptor = new GpuBufferDescriptor(16, GpuBufferUsage.TransferDestination);
        Assert.Throws<InvalidOperationException>(() => descriptor.ValidateReadbackRange(0, 1));
    }

    [Fact]
    public void ValidateReadbackRange_RejectsOutOfBoundsAndOverflowingRanges()
    {
        var descriptor = new GpuBufferDescriptor(16, GpuBufferUsage.TransferSource);
        Assert.Throws<ArgumentOutOfRangeException>(() => descriptor.ValidateReadbackRange(17, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => descriptor.ValidateReadbackRange(8, 9));
        var huge = new GpuBufferDescriptor(ulong.MaxValue, GpuBufferUsage.TransferSource);
        Assert.Throws<ArgumentOutOfRangeException>(() => huge.ValidateReadbackRange(ulong.MaxValue - 3, 4));
    }

    [Fact]
    public void ValidateReadbackRange_RejectsManagedArrayLengthOverflow()
    {
        var descriptor = new GpuBufferDescriptor((ulong)int.MaxValue + 1, GpuBufferUsage.TransferSource);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => descriptor.ValidateReadbackRange(0, (ulong)int.MaxValue + 1));
    }

    [Fact]
    public void GpuDeviceInfo_PreservesAvailableDeviceDiagnostics()
    {
        var info = new GpuDeviceInfo(
            "Workshop Test GPU",
            "TestAdapter",
            VendorId: 0x1234,
            DeviceId: 0x5678,
            DedicatedMemoryBytes: 1024UL * 1024 * 1024,
            IsSoftware: false);
        Assert.Equal("Workshop Test GPU", info.Name);
        Assert.Equal("TestAdapter", info.Backend);
        Assert.Equal(0x1234u, info.VendorId);
        Assert.Equal(0x5678u, info.DeviceId);
        Assert.Equal(1024UL * 1024 * 1024, info.DedicatedMemoryBytes);
        Assert.False(info.IsSoftware);
    }

    [Fact]
    public void GpuDeviceInfo_AllowsUnknownOptionalHardwareDetails()
    {
        var info = new GpuDeviceInfo("Unknown device", "DiagnosticAdapter");
        Assert.Null(info.VendorId);
        Assert.Null(info.DeviceId);
        Assert.Null(info.DedicatedMemoryBytes);
        Assert.False(info.IsSoftware);
    }
}
