# Shallow Water Observation

This sample is the first browser-side inspection surface for the Physics shallow-water snapshot contract.

- [Open the observation](./)
- [Snapshot fixture](./shallow-water-observation.json)
- [Physics snapshot contract](https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/Physics/Hydrodynamics/BathymetricShallowWaterSnapshot2D.cs)
- [Physics exporter source](https://github.com/TrentBest/TheSingularityWorkshop.Physics/tree/development/samples/ShallowWaterSnapshotExporter)

The fixture is a deterministic capture of the 3 × 2 basin created by the Physics exporter. The exporter calls `BathymetricShallowWaterBasin2D.CaptureSnapshot()`; the page consumes the resulting snapshot JSON without advancing or reimplementing the solver.

The current sample is intentionally an observation proof, not a live simulation, GPU renderer, or claim that the C# Visualize backend is executing in the browser. It visualizes captured scalar fields and preserves the snapshot's model identity, schema, units, row-major ordering, and basin-local coordinate convention. No world-space origin or vertical datum is inferred.

To regenerate the fixture from the Physics repository:

```sh
dotnet run --project samples/ShallowWaterSnapshotExporter/ShallowWaterSnapshotExporter.csproj -- ../TheSingularityWorkshop.Visualize/samples/ShallowWaterObservation/shallow-water-observation.json
```

Run the exporter from the Physics repository root. It targets .NET 10 and references the local Physics project; it does not publish a NuGet package.
