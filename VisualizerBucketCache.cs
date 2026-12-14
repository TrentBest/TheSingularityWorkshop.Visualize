namespace TheSingularityWorkshop.Visualize;

/// <summary>Renderer-owned refresh state for one observer-relative bucket.</summary>
public enum VisualizerBucketRefreshState
{
    /// <summary>The upstream owner reports the bucket's current output as valid.</summary>
    Valid = 0,
    /// <summary>The upstream owner reports that the bucket is due for refresh.</summary>
    Due = 1,
    /// <summary>The upstream owner reports that the bucket output has been invalidated.</summary>
    Invalidated = 2
}

/// <summary>
/// Opaque upstream identity and revision vector for one classified Event-Horizon bucket.
/// Visualize consumes this classification; it does not calculate horizons or assign buckets.
/// </summary>
public sealed record VisualizerBucketWorkRequest
{
    public VisualizerBucketWorkRequest(
        ulong eventHorizonId, ulong bucketId, string bucketName,
        ulong sourceRevision, ulong membershipRevision, ulong resourceRevision,
        ulong observerRevision, ulong dependencyRevision,
        VisualizerBucketRefreshState refreshState)
    {
        if (eventHorizonId == 0) throw new ArgumentOutOfRangeException(nameof(eventHorizonId));
        if (bucketId == 0) throw new ArgumentOutOfRangeException(nameof(bucketId));
        if (string.IsNullOrWhiteSpace(bucketName)) throw new ArgumentException("A stable upstream bucket name is required.", nameof(bucketName));
        if (sourceRevision == 0) throw new ArgumentOutOfRangeException(nameof(sourceRevision));
        if (membershipRevision == 0) throw new ArgumentOutOfRangeException(nameof(membershipRevision));
        if (resourceRevision == 0) throw new ArgumentOutOfRangeException(nameof(resourceRevision));
        if (observerRevision == 0) throw new ArgumentOutOfRangeException(nameof(observerRevision));
        if (dependencyRevision == 0) throw new ArgumentOutOfRangeException(nameof(dependencyRevision));
        if (!Enum.IsDefined(refreshState)) throw new ArgumentOutOfRangeException(nameof(refreshState));

        EventHorizonId = eventHorizonId;
        BucketId = bucketId;
        BucketName = bucketName;
        SourceRevision = sourceRevision;
        MembershipRevision = membershipRevision;
        ResourceRevision = resourceRevision;
        ObserverRevision = observerRevision;
        DependencyRevision = dependencyRevision;
        RefreshState = refreshState;
    }

    public ulong EventHorizonId { get; }
    public ulong BucketId { get; }
    public string BucketName { get; }
    public ulong SourceRevision { get; }
    public ulong MembershipRevision { get; }
    public ulong ResourceRevision { get; }
    public ulong ObserverRevision { get; }
    public ulong DependencyRevision { get; }
    public VisualizerBucketRefreshState RefreshState { get; }
}

/// <summary>Opaque token for a single in-flight replacement of a bucket output.</summary>
public sealed record VisualizerBucketRefreshTicket(
    ulong EventHorizonId, ulong BucketId, long Generation, VisualizerBucketWorkRequest Work);

/// <summary>Cached output and whether it is current for the latest upstream request.</summary>
public sealed record VisualizerBucketCacheSnapshot<TPayload>(
    TPayload Payload, VisualizerBucketWorkRequest ProducedFor, bool IsCurrent);

/// <summary>
/// Thread-safe CPU-side publication gate for independently cached bucket outputs.
/// It retains the previous output while a replacement is being prepared and rejects stale candidates.
/// This class stores opaque payloads; it does not allocate GPU memory or execute rendering.
/// </summary>
public sealed class VisualizerBucketCache<TPayload> where TPayload : notnull
{
    private readonly object _gate = new();
    private readonly Dictionary<(ulong Horizon, ulong Bucket), Entry> _entries = [];
    private readonly Dictionary<(ulong Horizon, ulong Bucket), long> _generations = [];

    /// <summary>
    /// Gets the last published output for the bucket. IsCurrent is false when any revision changed
    /// or the upstream owner marks the bucket Due/Invalidated; callers may keep it visible as fallback.
    /// </summary>
    public bool TryGet(VisualizerBucketWorkRequest request, out VisualizerBucketCacheSnapshot<TPayload>? snapshot)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            var identity = (request.EventHorizonId, request.BucketId);
            if (!_entries.TryGetValue(identity, out var entry))
            {
                snapshot = null;
                return false;
            }

            snapshot = new VisualizerBucketCacheSnapshot<TPayload>(
                entry.Payload, entry.Work,
                request.RefreshState == VisualizerBucketRefreshState.Valid && SameWork(entry.Work, request));
            return true;
        }
    }

    /// <summary>Begins a replacement for an upstream bucket reported Due or Invalidated.</summary>
    public VisualizerBucketRefreshTicket BeginRefresh(VisualizerBucketWorkRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.RefreshState == VisualizerBucketRefreshState.Valid)
            throw new InvalidOperationException("A valid bucket does not request replacement work.");

        lock (_gate)
        {
            var identity = (request.EventHorizonId, request.BucketId);
            var generation = _generations.TryGetValue(identity, out var current) ? checked(current + 1) : 1;
            _generations[identity] = generation;
            return new VisualizerBucketRefreshTicket(request.EventHorizonId, request.BucketId, generation, request);
        }
    }

    /// <summary>
    /// Publishes a completed candidate only if its ticket is still the newest and the current
    /// upstream request still has the exact same identity and revision vector.
    /// </summary>
    public bool TryPublish(
        VisualizerBucketRefreshTicket ticket, VisualizerBucketWorkRequest currentRequest, TPayload candidate)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ArgumentNullException.ThrowIfNull(currentRequest);
        ArgumentNullException.ThrowIfNull(candidate);
        if (currentRequest.RefreshState == VisualizerBucketRefreshState.Valid) return false;
        if (ticket.EventHorizonId != currentRequest.EventHorizonId ||
            ticket.BucketId != currentRequest.BucketId || !SameWork(ticket.Work, currentRequest))
            return false;

        lock (_gate)
        {
            var identity = (ticket.EventHorizonId, ticket.BucketId);
            if (!_generations.TryGetValue(identity, out var generation) || generation != ticket.Generation)
                return false;

            // Atomic replacement: the prior payload remains available until this point.
            _entries[identity] = new Entry(candidate, currentRequest);
            return true;
        }
    }

    private static bool SameWork(VisualizerBucketWorkRequest left, VisualizerBucketWorkRequest right) =>
        left.EventHorizonId == right.EventHorizonId &&
        left.BucketId == right.BucketId &&
        StringComparer.Ordinal.Equals(left.BucketName, right.BucketName) &&
        left.SourceRevision == right.SourceRevision &&
        left.MembershipRevision == right.MembershipRevision &&
        left.ResourceRevision == right.ResourceRevision &&
        left.ObserverRevision == right.ObserverRevision &&
        left.DependencyRevision == right.DependencyRevision;

    private sealed record Entry(TPayload Payload, VisualizerBucketWorkRequest Work);
}
