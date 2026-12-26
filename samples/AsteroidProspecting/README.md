# Asteroid Prospecting

Deterministic, browser-hosted asteroid-field visitor slice for Visualize #72, now consuming the two independent ShipBuilder CI artifact payloads.

- Seeded, bounded field of 1–128 authored blockout bodies.
- Target acquisition is an explicit identity selection.
- Render data uses the existing Visualize browser submission command shape; no second renderer or physics solver.
- `browser-navigation-adapter.mjs` captures browser keyboard, pointer, focus/visibility and touch-control input and maps it to the existing `workshop.navigation.move` / `workshop.navigation.look` semantic payload contract from FSM_UserIO.
- The prospecting page now attaches that adapter to the focused canvas and exposes a visible input-proposal monitor plus touch probe buttons. These prove browser event capture and semantic-envelope output only; proposals are not applied to craft/camera state, and this is not an instantiated C# FSM_UserIO host or a Physics commit.
- The adapter is a source adapter only: it does not move the craft, own a camera, integrate dynamics, resolve collision, or claim Physics authority. A consuming WebApp host must validate intents and apply them through the authoritative host/Physics path before the cockpit can be called navigable.
- The ShipBuilder survey replay and Physics material observations are preserved as separate fixtures under their native schemas.
- The adapter rejects asteroid identity/revision, geometry revision, Physics source SHA, coordinate frame or unit drift before accepting material observations.
- Survey dispositions remain distinct: measured, estimated, and unknown. Confidence and evidence references are preserved.
- Opaque material catalogue IDs remain identities only; they do not imply composition, density, mass, grade, or value.
- `shipbuilder-artifact-provenance.json` pins the source ShipBuilder commit, workflow run, artifact IDs and ZIP SHA-256 digests.

**Evidence boundary:** these current CI artifacts are deterministic fixtures, not live spacecraft telemetry or real-world assays. Their evidence references begin with `fixture:`; the visitor labels them as fixtures. The sample binds the replay only to the first visual target (AST-001) and does not imply that the remaining authored blockouts have survey coverage. Unknown remains unknown.

Run tests from the Visualize root:

```sh
node --test samples/AsteroidProspecting/*.test.mjs
```

Next integration: connect the emitted semantic intents to a real WebApp host-owned player state and Renderer observer snapshot; then replace fixture artifact inputs with a production ShipBuilder survey run while retaining exact revision and coordinate-frame checks.
