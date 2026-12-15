namespace TheSingularityWorkshop.Visualize;

/// <summary>Describes the publication state of one requested bucket in a frame snapshot.</summary>
public enum VisualizerBucketFrameEntryState
{
    /// <summary>The bucket output matches the complete current request revision vector.</summary>
    Current = 0,
    /// <summary>A prior output exists for this bucket, but it is not current for this request.</summary>
    StaleFallback = 1,
    /// <summary>No previously published output exists for this requested bucket.</summary>
    Missing = 2
}

/// <summary>
/// One request-ordered bucket contribution captured for a display-frame assembly opportunity.
/// A stale fallback is retained data, not proof that its coverage is valid for the current view.
/// </summary>
/// <typeparam name="TPayload">Opaque Visualize-owned bucket output.</typeparam>
/// <param name="Request">The current upstream bucket request.</param>
/// <param name="Output">The last published output, when one exists.</param>
/// <param name="State">Whether the output is current, stale fallback, or missing.</param>
public sealed record VisualizerBucketFrameEntry<TPayload>(
    VisualizerBucketWorkRequest Request,
    VisualizerBucketCacheSnapshot<TPayload>? Output,
    VisualizerBucketFrameEntryState State)
    where TPayload : notnull;

/// <summary>
/// Immutable, request-ordered CPU snapshot of the bucket outputs available to one frame.
/// It distinguishes complete-current, complete-with-fallback, and incomplete sets without
/// claiming that stale image coverage is safe to reproject or that pixels have been composed.
/// </summary>
/// <typeparam name="TPayload">Opaque Visualize-owned bucket output.</typeparam>
public sealed class VisualizerBucketFrameSnapshot<TPayload> where TPayload : notnull
{
    private VisualizerBucketFrameSnapshot(IReadOnlyList<VisualizerBucketFrameEntry<TPayload>> entries)
    {
        Entries = entries;
        CurrentCount = entries.Count(entry => entry.State == VisualizerBucketFrameEntryState.Current);
        FallbackCount = entries.Count(entry => entry.State == VisualizerBucketFrameEntryState.StaleFallback);
        MissingCount = entries.Count(entry => entry.State == VisualizerBucketFrameEntryState.Missing);
        RequestedRefreshCount = entries.Count(entry => entry.Request.RefreshState != VisualizerBucketRefreshState.Valid);
    }

    /// <summary>Gets all requested bucket entries in caller-supplied order, including duplicates.</summary>
    public IReadOnlyList<VisualizerBucketFrameEntry<TPayload>> Entries { get; }

    /// <summary>Gets the number of outputs current for their complete request revision vector.</summary>
    public int CurrentCount { get; }

    /// <summary>Gets the number of prior outputs retained as stale fallbacks.</summary>
    public int FallbackCount { get; }

    /// <summary>Gets the number of requests for which no output has ever been published.</summary>
    public int MissingCount { get; }

    /// <summary>Gets the number of requests the upstream owner currently marks Due or Invalidated.</summary>
    public int RequestedRefreshCount { get; }

    /// <summary>Gets whether every requested bucket has some published output, current or fallback.</summary>
    public bool HasAllOutputs => MissingCount == 0;

    /// <summary>Gets whether every requested bucket has a current output and no fallback is needed.</summary>
    public bool IsFullyCurrent => HasAllOutputs && FallbackCount == 0;

    /// <summary>
    /// Captures a frame-level view from the request vector and one atomic cache snapshot.
    /// Requests must share one observer revision and each non-null output must belong to the
    /// requested horizon/bucket identity. A current output must also match every request revision.
    /// </summary>
    /// <param name="requests">The authoritative upstream requests for this frame.</param>
    /// <param name="outputs">The same-length, request-ordered result of one cache snapshot.</param>
    /// <returns>An immutable frame snapshot with explicit current, fallback, and missing states.</returns>
    public static VisualizerBucketFrameSnapshot<TPayload> Capture(
        IReadOnlyList<VisualizerBucketWorkRequest> requests,
        IReadOnlyList<VisualizerBucketCacheSnapshot<TPayload>?> outputs)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(outputs);

        var requestSnapshot = requests.ToArray();
        var outputSnapshot = outputs.ToArray();
        if (requestSnapshot.Length != outputSnapshot.Length)
            throw new ArgumentException("The output snapshot must contain exactly one entry per bucket request.", nameof(outputs));

        ulong? observerRevision = null;
        var entries = new VisualizerBucketFrameEntry<TPayload>[requestSnapshot.Length];
        for (var index = 0; index < requestSnapshot.Length; index++)
        {
            var request = requestSnapshot[index]
                ?? throw new ArgumentException($"Bucket request {index} is null.", nameof(requests));
            if (observerRevision is null)
                observerRevision = request.ObserverRevision;
            else if (observerRevision.Value != request.ObserverRevision)
                throw new ArgumentException("A frame bucket snapshot must use one observer revision.", nameof(requests));

            var output = outputSnapshot[index];
            if (output is null)
            {
                entries[index] = new VisualizerBucketFrameEntry<TPayload>(
                    request, null, VisualizerBucketFrameEntryState.Missing);
                continue;
            }

            var producedFor = output.ProducedFor;
            if (producedFor.EventHorizonId != request.EventHorizonId ||
                producedFor.BucketId != request.BucketId ||
                !StringComparer.Ordinal.Equals(producedFor.BucketName, request.BucketName))
                throw new ArgumentException(
                    $"Bucket output {index} belongs to a different Event Horizon or bucket identity.", nameof(outputs));

            var revisionsMatch =
                producedFor.SourceRevision == request.SourceRevision &&
                producedFor.MembershipRevision == request.MembershipRevision &&
                producedFor.ResourceRevision == request.ResourceRevision &&
                producedFor.ObserverRevision == request.ObserverRevision &&
                producedFor.DependencyRevision == request.DependencyRevision;
            var isCurrent = request.RefreshState == VisualizerBucketRefreshState.Valid &&
                revisionsMatch && output.IsCurrent;
            if (output.IsCurrent && !isCurrent)
                throw new ArgumentException(
                    $"Bucket output {index} is marked current but does not match the current valid request.", nameof(outputs));

            entries[index] = new VisualizerBucketFrameEntry<TPayload>(
                request,
                output,
                isCurrent
                    ? VisualizerBucketFrameEntryState.Current
                    : VisualizerBucketFrameEntryState.StaleFallback);
        }

        return new VisualizerBucketFrameSnapshot<TPayload>(Array.AsReadOnly(entries));
    }
}
