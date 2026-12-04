namespace TheSingularityWorkshop.Visualize.GPU;

/// <summary>Owns a selected GPU device and creates resources for explicit submission.</summary>
/// <remarks>
/// Implementations are native-API adapters. They must validate backend constraints, report useful
/// diagnostics, and defer reclamation of in-flight resources until synchronization makes it safe.
/// This contract intentionally does not expose API-specific handles or dictate a windowing toolkit.
/// </remarks>
public interface IGpuDevice : IAsyncDisposable
{
    /// <summary>Gets stable information about the selected device.</summary>
    GpuDeviceInfo Info { get; }

    /// <summary>Creates a buffer using an explicit size and usage declaration.</summary>
    /// <remarks>Implementations should call <see cref="GpuBufferDescriptor.Validate"/> before native allocation.</remarks>
    ValueTask<IGpuBuffer> CreateBufferAsync(
        GpuBufferDescriptor descriptor,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Uploads one contiguous memory region into a GPU buffer.
    /// Implementations must reject disposed buffers and out-of-range writes.
    /// Use <see cref="GpuBufferDescriptor.ValidateUploadRange"/> for overflow-safe range validation.
    /// </summary>
    ValueTask UploadAsync(
        IGpuBuffer destination,
        ReadOnlyMemory<byte> source,
        ulong destinationOffset = 0,
        CancellationToken cancellationToken = default);

    /// <summary>Copies a bounded GPU buffer region into a new caller-owned byte array.</summary>
    /// <remarks>
    /// The source must declare <see cref="GpuBufferUsage.TransferSource"/>. A successful return
    /// means the transfer has completed and the returned snapshot is independent of the GPU
    /// allocation. Implementations must not return while the requested bytes are in flight.
    /// Cancellation may prevent work not yet submitted; after submission, resources must remain
    /// alive until native work is safely complete before cancellation is reported.
    /// </remarks>
    ValueTask<byte[]> ReadbackAsync(
        IGpuBuffer source,
        ulong sizeInBytes,
        ulong sourceOffset = 0,
        CancellationToken cancellationToken = default);
}
