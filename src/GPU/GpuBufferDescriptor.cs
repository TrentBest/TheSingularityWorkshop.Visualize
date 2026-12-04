namespace TheSingularityWorkshop.Visualize.GPU;

/// <summary>Describes a GPU buffer without exposing an API-specific handle.</summary>
/// <param name="SizeInBytes">Requested buffer size in bytes; must be positive.</param>
/// <param name="Usage">Intended buffer usages.</param>
/// <param name="Label">Optional diagnostic label.</param>
public readonly record struct GpuBufferDescriptor(
    ulong SizeInBytes,
    GpuBufferUsage Usage,
    string? Label = null)
{
    /// <summary>Validates this descriptor before native allocation.</summary>
    public void Validate()
    {
        if (SizeInBytes == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(SizeInBytes), SizeInBytes, "GPU buffer size must be greater than zero.");
        }

        if (Usage == GpuBufferUsage.None)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Usage), Usage, "At least one GPU buffer usage must be specified.");
        }

        const GpuBufferUsage allUsages =
            GpuBufferUsage.Vertex |
            GpuBufferUsage.Index |
            GpuBufferUsage.ShaderRead |
            GpuBufferUsage.ShaderWrite |
            GpuBufferUsage.TransferDestination |
            GpuBufferUsage.TransferSource |
            GpuBufferUsage.Indirect;

        if ((Usage & ~allUsages) != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Usage), Usage, "GPU buffer usage contains unsupported flag bits.");
        }
    }

    /// <summary>
    /// Validates a contiguous upload range against this buffer's declared size.
    /// </summary>
    /// <remarks>
    /// The subtraction-based bounds check avoids overflow when offsets or lengths approach
    /// <see cref="ulong.MaxValue"/>. A zero-byte upload is allowed at any offset from zero
    /// through the end of the buffer.
    /// </remarks>
    /// <param name="destinationOffset">Byte offset in the destination buffer.</param>
    /// <param name="uploadSizeInBytes">Number of bytes to upload.</param>
    public void ValidateUploadRange(ulong destinationOffset, ulong uploadSizeInBytes)
    {
        Validate();

        if (destinationOffset > SizeInBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(destinationOffset),
                destinationOffset,
                "GPU upload offset exceeds the destination buffer size.");
        }

        if (uploadSizeInBytes > SizeInBytes - destinationOffset)
        {
            throw new ArgumentOutOfRangeException(
                nameof(uploadSizeInBytes),
                uploadSizeInBytes,
                "GPU upload range exceeds the destination buffer size.");
        }
    }

    /// <summary>Validates a contiguous readback range and its transfer-source usage.</summary>
    /// <remarks>The result is a managed byte array, so the requested length cannot exceed <see cref="int.MaxValue"/>.</remarks>
    public void ValidateReadbackRange(ulong sourceOffset, ulong readbackSizeInBytes)
    {
        Validate();

        if ((Usage & GpuBufferUsage.TransferSource) == 0)
            throw new InvalidOperationException("GPU readback requires the buffer to declare TransferSource usage.");

        if (sourceOffset > SizeInBytes)
            throw new ArgumentOutOfRangeException(nameof(sourceOffset), sourceOffset, "GPU readback offset exceeds the source buffer size.");

        if (readbackSizeInBytes > SizeInBytes - sourceOffset)
            throw new ArgumentOutOfRangeException(nameof(readbackSizeInBytes), readbackSizeInBytes, "GPU readback range exceeds the source buffer size.");

        if (readbackSizeInBytes > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(readbackSizeInBytes), readbackSizeInBytes, "GPU readback cannot exceed the maximum managed byte-array length.");
    }
}
