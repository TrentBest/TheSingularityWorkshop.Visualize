# Asteroid Prospecting

Deterministic, browser-hosted asteroid-field contract slice for Visualize #72.

- Seeded, bounded field of 1–128 authored blockout bodies.
- Target acquisition is an explicit identity selection.
- Render data uses the existing Visualize browser submission command shape; no second renderer or physics solver.
- The included Physics observation document is synthetic. It preserves an opaque material catalogue ID and the Supported / Unknown distinction; it does not claim composition, density, mass, grade, value, or live sensor output.

Run tests from the Visualize root:

```sh
node --test samples/AsteroidProspecting/asteroid-field.test.mjs
```

Next integration: load the two independent ShipBuilder CI artifacts (survey replay and Physics material observations) and validate exact pins before cockpit presentation. This local fixture is only a deterministic UI contract proof.
