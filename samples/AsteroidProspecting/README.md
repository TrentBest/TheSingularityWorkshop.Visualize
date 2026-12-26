# Asteroid Prospecting

Deterministic, browser-hosted asteroid-field visitor slice for Visualize #72, now consuming the two independent ShipBuilder CI artifact payloads.

- Seeded, bounded field of 1–128 authored blockout bodies.
- Target acquisition is an explicit identity selection.
- Render data uses the existing Visualize browser submission command shape; no second renderer or physics solver.
- The ShipBuilder survey replay and Physics material observations are preserved as separate fixtures under their native schemas.
- The adapter rejects asteroid identity/revision, geometry revision, Physics source SHA, coordinate frame or unit drift before accepting material observations.
- Survey dispositions remain distinct: measured, estimated, and unknown. Confidence and evidence references are preserved.
- Opaque material catalogue IDs remain identities only; they do not imply composition, density, mass, grade, or value.
- `shipbuilder-artifact-provenance.json` pins the source ShipBuilder commit, workflow run, artifact IDs and ZIP SHA-256 digests.

**Evidence boundary:** these current CI artifacts are deterministic fixtures, not live spacecraft telemetry or real-world assays. Their evidence references begin with `fixture:`; the visitor labels them as fixtures. The sample binds the replay only to the first visual target (AST-001) and does not imply that the remaining authored blockouts have survey coverage. Unknown remains unknown.

Run tests from the Visualize root:

```sh
node --test samples/AsteroidProspecting/asteroid-field.test.mjs
```

Next integration: replace fixture artifact inputs with a production ShipBuilder survey run while retaining the same exact revision and coordinate-frame checks.
