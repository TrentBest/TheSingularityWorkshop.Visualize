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
    /// <summary>Creates a request using the authoritative upstream horizon, bucket, and revision identity.</summary>
    /// <param name="eventHorizonId">Opaque Event Horizon identity assigned by Renderer.</param>
    /// <param name="bucketId">Opaque named-bucket identity assigned by Renderer.</param>
    /// <param name="bucketName">Stable diagnostic name for the upstream bucket.</param>
    /// <param name="sourceRevision">Revision of the bucket's source content.</param>
    /// <param name="membershipRevision">Revision of the bucket's member set.</param>
    /// <param name="resourceRevision">Revision of Visualize resource inputs.</param>
    /// <param name="observerRevision">Revision of observer context used by upstream classification.</param>
    /// <param name="dependencyRevision">Revision of dependencies relevant to this bucket.</param>
    /// <param name="refreshState">Upstream due/valid/invalidated state; Visualize does not calculate it.</param>
    public VisualizerBucketWorkRequest(
        ulong eventHorizonId, ulong bucketId, string bucketName,
        ulong sourceRevision, ulong membershipRevision, ulong resourceRevision,
        ulong observerRevision, ulong dependencyRevision,
        VisualizerBucketRefreshState refreshState)
    {
        if (eventHorizonId == 0) throw new ArgumentOutOfRangeException(nameof(eventHorizonId));
        if (bucketId == 0) throw new ArgumentOutOfRangeException(nameof(bucketId));
        if (string.IsNullOrWhiteSpace(bucketName)) throw new ArgumentException("A stable upstream bucket name is required.", nameof(bucketName));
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

    /// <summary>Opaque Event Horizon identity assigned by Renderer; Visualize does not derive it.</summary>
    public ulong EventHorizonId { get; }
    /// <summary>Opaque bucket identity assigned by Renderer.</summary>
    public ulong BucketId { get; }
    /// <summary>Stable upstream bucket name for diagnostics and traceability.</summary>
    public string BucketName { get; }
    /// <summary>Revision of the source content represented by this bucket.</summary>
    public ulong SourceRevision { get; }
    /// <summary>Revision of the bucket's upstream membership.</summary>
    public ulong MembershipRevision { get; }
    /// <summary>Revision of Visualize-owned resource inputs used to produce the payload.</summary>
    public ulong ResourceRevision { get; }
    /// <summary>Observer-context revision supplied by the upstream owner.</summary>
    public ulong ObserverRevision { get; }
    /// <summary>Revision of dependencies relevant to the bucket output.</summary>
    public ulong DependencyRevision { get; }
    /// <summary>Upstream refresh policy state consumed without reclassification.</summary>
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
    // Only in-flight tickets are retained. A cache-wide unique generation prevents ABA after removal.
    private readonly Dictionary<(ulong Horizon, ulong Bucket), long> _activeGenerations = [];
    private long _nextGeneration;

    /// <summary>
    /// Captures the requested bucket outputs under one cache lock, preserving request order and requiring
    /// one observer revision across the request set. Missing buckets are represented by null entries;
    /// stale outputs remain present with
    /// <see cref="VisualizerBucketCacheSnapshot{TPayload}.IsCurrent"/> set to false.
    /// Repeated identities produce repeated positions referencing the same captured payload generation.
    /// </summary>
    /// <param name="requests">The authoritative bucket requests for one composition snapshot.</param>
    /// <returns>An immutable, request-ordered CPU snapshot of all currently published outputs.</returns>
    public IReadOnlyList<VisualizerBucketCacheSnapshot<TPayload>?> GetSnapshot(
        IReadOnlyList<VisualizerBucketWorkRequest> requests)
    {
        ArgumentNullException.ThrowIfNull(requests);
        var requestSnapshot = requests.ToArray();
        ulong? observerRevision = null;
        foreach (var request in requestSnapshot)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (observerRevision is null)
                observerRevision = request.ObserverRevision;
            else if (observerRevision.Value != request.ObserverRevision)
                throw new ArgumentException(
                    "A bucket snapshot must use one observer revision across all requested buckets.",
                    nameof(requests));
        }

        var snapshots = new VisualizerBucketCacheSnapshot<TPayload>?[requestSnapshot.Length];

        lock (_gate)
        {
            for (var index = 0; index < requestSnapshot.Length; index++)
            {
                var request = requestSnapshot[index];
                var identity = (request.EventHorizonId, request.BucketId);
                if (!_entries.TryGetValue(identity, out var entry))
                    continue;

                snapshots[index] = new VisualizerBucketCacheSnapshot<TPayload>(
                    entry.Payload, entry.Work,
                    request.RefreshState == VisualizerBucketRefreshState.Valid && SameWork(entry.Work, request));
            }
        }

        return Array.AsReadOnly(snapshots);
    }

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
            var generation = checked(_nextGeneration + 1);
            _nextGeneration = generation;
            _activeGenerations[identity] = generation;
            return new VisualizerBucketRefreshTicket(request.EventHorizonId, request.BucketId, generation, request);
        }
    }

    /// <summary>
    /// Publishes a completed candidate only after the upstream owner reports the exact same
    /// identity/revision vector as Valid, and only if its ticket is still the newest.
    /// </summary>
    public bool TryPublish(
        VisualizerBucketRefreshTicket ticket, VisualizerBucketWorkRequest currentRequest, TPayload candidate)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ArgumentNullException.ThrowIfNull(currentRequest);
        ArgumentNullException.ThrowIfNull(candidate);

        // Due/Invalidated describes work that is still outstanding or unusable. A candidate
        // must not become visible merely because its revisions match; upstream completion
        // must first transition the request to Valid.
        if (currentRequest.RefreshState != VisualizerBucketRefreshState.Valid ||
            ticket.EventHorizonId != currentRequest.EventHorizonId ||
            ticket.BucketId != currentRequest.BucketId ||
            !SameWork(ticket.Work, currentRequest))
            return false;

        lock (_gate)
        {
            var identity = (ticket.EventHorizonId, ticket.BucketId);
            if (!_activeGenerations.TryGetValue(identity, out var generation) || generation != ticket.Generation)
                return false;

            // Atomic replacement: the prior payload remains available until this point.
            _entries[identity] = new Entry(candidate, currentRequest);
            _activeGenerations.Remove(identity);
            return true;
        }
    }

    /// <summary>
    /// Removes one bucket's published output and invalidates any in-flight replacement for that identity.
    /// The cache drops its reference but does not dispose the payload; payload-resource ownership remains with the caller.
    /// </summary>
    /// <param name="eventHorizonId">Authoritative Event Horizon identity.</param>
    /// <param name="bucketId">Authoritative named-bucket identity.</param>
    /// <returns>True when a published output was removed; pending tickets are invalidated either way.</returns>
    public bool RemoveBucket(ulong eventHorizonId, ulong bucketId)
    {
        if (eventHorizonId == 0) throw new ArgumentOutOfRangeException(nameof(eventHorizonId));
        if (bucketId == 0) throw new ArgumentOutOfRangeException(nameof(bucketId));

        lock (_gate)
        {
            var identity = (eventHorizonId, bucketId);
            _activeGenerations.Remove(identity);
            return _entries.Remove(identity);
        }
    }

    /// <summary>
    /// Removes every published output and invalidates every in-flight replacement ticket.
    /// The cache drops its references but does not dispose payloads.
    /// </summary>
    public void Clear()
    {
        lock (_gate)
        {
            _activeGenerations.Clear();
            _entries.Clear();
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
