using System.Numerics;
using System.Text.Json;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GuiSvg;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;

var outputDirectory = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.GetFullPath("artifacts/observer-frame");
Directory.CreateDirectory(outputDirectory);

var horizons = new[]
{
    new EventHorizon("Interactive", 5, 60),
    new EventHorizon("Near", 20, 30),
    new EventHorizon("Distant", 100, 1)
};
var subjects = new[]
{
    new Subject(501, "Survey drone", new Vector3(2, 0, 0), new Vector4(0.25f, 0.9f, 0.95f, 1)),
    new Subject(502, "Cargo lifter", new Vector3(10, 0, 0), new Vector4(1f, 0.72f, 0.32f, 1)),
    new Subject(503, "Landing beacon", new Vector3(30, 0, 0), new Vector4(0.5f, 0.75f, 1f, 1)),
    new Subject(504, "Relay mast", new Vector3(80, 0, 0), new Vector4(0.72f, 0.55f, 1f, 1))
};
var catalog = new VisualizerResourceCatalog();
var detailedGeometry = new VisualizerResourceId(1);
var distantGeometry = new VisualizerResourceId(2);
catalog.SetGeometry(detailedGeometry, MarkerMesh(detailed: true));
catalog.SetGeometry(distantGeometry, MarkerMesh(detailed: false));
for (var i = 0; i < subjects.Length; i++)
    catalog.SetMaterial(new VisualizerResourceId((ulong)(10 + i)), new VisualizerMaterial(1, subjects[i].Color));

var first = await RenderObserver(0, "observer-x-000.svg");
var second = await RenderObserver(50, "observer-x-050.svg");
var handoff = await RenderGapFreeHandoff();
if (first.Rows.Select(row => row.Representation).SequenceEqual(second.Rows.Select(row => row.Representation)))
    throw new InvalidOperationException("Moving the observer did not change any representation decisions.");
if (first.CommandCount != subjects.Length || second.CommandCount != subjects.Length)
    throw new InvalidOperationException("Expected one stable-identity draw command per subject in both frames.");

var report = new
{
    evidence = "Renderer policy + RenderFrame -> RendererFrameAdapter -> Visualizer -> GUI.SVG",
    backend = "CPU/SVG",
    gpuSubmission = false,
    subjects = subjects.Length,
    frames = new[] { first, second },
    handoff,
    boundary = "This proves observer-driven representation selection reaches generated Visualize/GUI.SVG output. It does not measure GPU work, timing, allocations, or production renderer scheduling."
};
var reportPath = Path.Combine(outputDirectory, "observer-frame-report.json");
await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
Console.WriteLine($"Observer x=0: {first.CommandCount} commands, {first.IndexCount} selected indices -> {first.Output}");
Console.WriteLine($"Observer x=50: {second.CommandCount} commands, {second.IndexCount} selected indices -> {second.Output}");
Console.WriteLine($"Report -> {reportPath}");

async Task<FrameReport> RenderObserver(float observerX, string fileName)
{
    var commands = new List<RenderDrawCommand>();
    var rows = new List<SubjectReport>();
    for (var i = 0; i < subjects.Length; i++)
    {
        var subject = subjects[i];
        var distance = Vector3.Distance(new Vector3(observerX, 0, 0), subject.Position);
        var horizon = ObserverDistance.Select(distance, horizons);
        var representation = horizon.Name switch
        {
            "Interactive" => RendererRepresentation.Interactive,
            "Near" => RendererRepresentation.Near,
            "Distant" => RendererRepresentation.Distant,
            _ => throw new InvalidOperationException($"Unexpected horizon '{horizon.Name}'.")
        };
        var isDetailed = representation is RendererRepresentation.Interactive or RendererRepresentation.Near;
        var indexCount = isDetailed ? 24 : 6;
        var normalizedX = (subject.Position.X - 40f) / 100f;
        var transform = Matrix4x4.CreateScale(isDetailed ? 1f : 0.75f) *
            Matrix4x4.CreateTranslation(normalizedX, subject.Position.Y, 0);
        commands.Add(new RenderDrawCommand(
            new RenderResourceId((isDetailed ? detailedGeometry : distantGeometry).Value),
            new RenderResourceId((ulong)(10 + i)),
            transform,
            indexCount, 0, 0, representation,
            entity: new RenderEntityId(subject.Id)));
        rows.Add(new SubjectReport(subject.Name, subject.Id, Math.Round(distance, 2), horizon.Name, representation.ToString(), indexCount));
    }

    var frame = new RenderFrame(
        new RenderView(new Vector3(observerX, 0, 0), Matrix4x4.Identity, Matrix4x4.Identity),
        commands);
    var visualizerFrame = new RendererFrameAdapter().Adapt(frame);
    if (visualizerFrame.Commands.Count != frame.Commands.Count)
        throw new InvalidOperationException("RendererFrameAdapter changed the frame command count.");
    for (var i = 0; i < frame.Commands.Count; i++)
    {
        if (frame.Commands[i].Entity.Value != visualizerFrame.Commands[i].Entity.Value ||
            frame.Commands[i].Representation.ToString() != visualizerFrame.Commands[i].Representation.ToString())
            throw new InvalidOperationException($"RendererFrameAdapter changed identity or representation at command {i}.");
    }

    var output = Path.Combine(outputDirectory, fileName);
    await using var visualizer = new Visualizer(
        new GuiSvgVisualizerBackend(
            output,
            backgroundColor: "#08111d",
            gridColor: "#1a3445",
            sceneLabel: $"Observer-driven frame / X={observerX:0} / Renderer -> Visualize -> GUI.SVG",
            drawGrid: true),
        catalog);
    var result = await visualizer.RenderAsync(visualizerFrame);
    if (result.SubmittedDrawCount != subjects.Length)
        throw new InvalidOperationException($"Expected {subjects.Length} SVG draw submissions; got {result.SubmittedDrawCount}.");
    return new FrameReport(observerX, output, result.SubmittedDrawCount, rows.Sum(row => row.SelectedIndices), rows);
}

async Task<HandoffReport> RenderGapFreeHandoff()
{
    var handoffHorizons = new[]
    {
        new EventHorizon("Interactive", 5, 60),
        new EventHorizon("Near", 20, 30),
        new EventHorizon("Distant", 100, 1),
        new EventHorizon("Semantic", 1_000, 0.5)
    };
    var handoffPolicy = new ObserverRepresentationPolicy(handoffHorizons.Select(horizon =>
        new RepresentationHorizonRule(horizon, Enum.Parse<RepresentationTarget>(horizon.Name))).ToArray());
    var handoffBuckets = handoffHorizons.Select(horizon =>
        new EventHorizonBucket($"handoff-survey-drone:{horizon.Name}", horizon, horizon.UpdatesPerSecond)).ToArray();
    using var coordinator = new ObserverRepresentationCoordinator(
        handoffPolicy, handoffBuckets, "visualize-observer-handoff-proof");

    const long sourceRevision = 1;
    const long observerRevision = 3;
    const string sourceId = "survey-drone-9001";
    var initial = new HorizonRepresentation(
        "semantic-initial", "Semantic", sourceRevision, observerRevision,
        IsReady: true, CoversObserverView: true)
    {
        SourceId = sourceId
    };
    var handoff = new HorizonRepresentationHandoff(initial);
    var observerPosition = Vector3.Zero;
    var subject = new Subject(9001, "Handoff survey drone",
        new Vector3(18.1f, 0, 0), new Vector4(0.25f, 0.9f, 0.95f, 1));
    var evaluation = coordinator.Evaluate(
        Vector3.Distance(observerPosition, subject.Position),
        sourceRevision,
        observerRevision,
        new DateTimeOffset(2026, 12, 4, 2, 0, 0, TimeSpan.Zero));
    var ticket = evaluation.RefreshTicket
        ?? throw new InvalidOperationException("The selected Near bucket must request its initial refresh.");
    if (evaluation.Decision.Representation != RepresentationTarget.Near)
        throw new InvalidOperationException($"Expected Near selection; got {evaluation.Decision.Representation}.");

    const string candidateId = "near-survey-drone-9001";
    handoff.Stage(new HorizonRepresentation(
        candidateId, evaluation.Decision.Horizon.Name, sourceRevision, observerRevision,
        IsReady: false, CoversObserverView: false)
    {
        SourceId = sourceId
    });

    RenderFrame CreateHandoffFrame(HorizonRepresentation selected)
    {
        var representation = Enum.Parse<RendererRepresentation>(selected.HorizonName);
        var detailed = representation is RendererRepresentation.Interactive or RendererRepresentation.Near;
        var command = new RenderDrawCommand(
            new RenderResourceId((detailed ? detailedGeometry : distantGeometry).Value),
            new RenderResourceId(10),
            Matrix4x4.CreateTranslation((subject.Position.X - 40f) / 100f, subject.Position.Y, 0),
            detailed ? 24 : 6, 0, 0, representation,
            entity: new RenderEntityId(subject.Id));
        return new RenderFrame(
            new RenderView(observerPosition, Matrix4x4.Identity, Matrix4x4.Identity),
            new[] { command });
    }

    var pendingSnapshot = handoff.Snapshot;
    var pendingFrame = CreateHandoffFrame(pendingSnapshot.Current);
    var pendingAdapted = new RendererFrameAdapter().Adapt(pendingFrame);
    var pendingPath = Path.Combine(outputDirectory, "handoff-pending.svg");
    await using (var visualizer = new Visualizer(
        new GuiSvgVisualizerBackend(pendingPath, sceneLabel: "Gap-free handoff / replacement pending"),
        catalog))
    {
        var result = await visualizer.RenderAsync(pendingAdapted);
        if (result.SubmittedDrawCount != 1)
            throw new InvalidOperationException("The pending handoff frame must retain exactly one visible command.");
    }

    if (pendingFrame.Commands[0].Representation != RendererRepresentation.Semantic)
        throw new InvalidOperationException("The old semantic representation must remain visible during preparation.");
    if (!evaluation.Bucket.TryCompleteRefresh(ticket, ticket.StartedAt.AddMilliseconds(2)))
        throw new InvalidOperationException("The current Near bucket refresh should be accepted.");
    if (!handoff.UpdatePending(candidateId, isReady: true, coversObserverView: true, observerRevision) ||
        !handoff.TryCommit(sourceRevision, observerRevision))
    {
        throw new InvalidOperationException("The ready, covering Near candidate should commit for the current revisions.");
    }

    var committedFrame = CreateHandoffFrame(handoff.Snapshot.Current);
    var committedAdapted = new RendererFrameAdapter().Adapt(committedFrame);
    var committedPath = Path.Combine(outputDirectory, "handoff-committed.svg");
    await using (var visualizer = new Visualizer(
        new GuiSvgVisualizerBackend(committedPath, sceneLabel: "Gap-free handoff / replacement committed"),
        catalog))
    {
        var result = await visualizer.RenderAsync(committedAdapted);
        if (result.SubmittedDrawCount != 1)
            throw new InvalidOperationException("The committed handoff frame must contain exactly one visible command.");
    }

    if (committedFrame.Commands[0].Representation != RendererRepresentation.Near)
        throw new InvalidOperationException("The committed frame must select the prepared Near representation.");

    return new HandoffReport(
        "CPU/SVG",
        pendingFrame.Commands[0].Representation.ToString(),
        committedFrame.Commands[0].Representation.ToString(),
        pendingFrame.Commands.Count,
        committedFrame.Commands.Count,
        true,
        true,
        pendingPath,
        committedPath);
}

static VisualizerGeometry MarkerMesh(bool detailed)
{
    if (!detailed)
        return new VisualizerGeometry(1,
        [
            Vertex(0, 0.026f), Vertex(0.026f, 0), Vertex(0, -0.026f), Vertex(-0.026f, 0)
        ], [0, 1, 2, 0, 2, 3]);

    var vertices = new List<VisualizerVertex> { Vertex(0, 0) };
    const int segments = 8;
    for (var i = 0; i < segments; i++)
    {
        var angle = i * MathF.Tau / segments;
        vertices.Add(Vertex(MathF.Cos(angle) * 0.026f, MathF.Sin(angle) * 0.026f));
    }
    var indices = new List<uint>();
    for (uint i = 1; i <= segments; i++)
    {
        indices.Add(0);
        indices.Add(i);
        indices.Add(i == segments ? 1u : i + 1);
    }
    return new VisualizerGeometry(1, vertices, indices);
}

static VisualizerVertex Vertex(float x, float y) =>
    new(new Vector3(x, y, 0), Vector3.UnitZ, Vector2.Zero, Vector4.One);

sealed record Subject(ulong Id, string Name, Vector3 Position, Vector4 Color);
sealed record SubjectReport(string Name, ulong EntityId, double Distance, string Horizon, string Representation, int SelectedIndices);
sealed record FrameReport(float ObserverX, string Output, int CommandCount, int IndexCount, IReadOnlyList<SubjectReport> Rows);
sealed record HandoffReport(string Backend, string PendingRepresentation, string CommittedRepresentation, int PendingCommandCount, int CommittedCommandCount, bool PendingFrameRendered, bool CommittedFrameRendered, string PendingOutput, string CommittedOutput);
