# UML — `StoryBuilderAuthoredSceneBeatManifest.cs`

**Source:** [`StoryBuilderAuthoredSceneBeatManifest.cs`](../../StoryBuilderAuthoredSceneBeatManifest.cs)

## Responsibility
Provides a read-only Visualize-side projection of StoryBuilder's `storybuilder.authored-scene-beat.v1` export. It preserves the exact source bytes and SHA-256 digest while exposing authored scene identity, revision, ordered beats, intent, duration, status, and text alternatives.

## Contract and behavior
- `Parse(ReadOnlySpan<byte>)` rejects empty input, malformed JSON, unsupported schema IDs, missing or unknown properties, duplicate properties, invalid UUIDs, duplicate beat IDs, and nonascending or duplicate beat sequence numbers.
- The adapter validates the shape and UUID identity of media references but does not perform full canonical JSON Schema validation; StoryBuilder's schema remains normative.
- `CopySourceBytes()` returns a defensive copy. `SourceSha256` is calculated over the exact exported bytes, not a normalized JSON reserialization.
- Text alternatives are limited to caption, transcript, and accessibility-description kinds and retain their authored language, text, attribution, and identity.
- The projection does not infer renderer commands, playback instructions, accepted canon, runtime evidence, media rights, or event occurrence.

## Neighborhood
```mermaid
classDiagram
  StoryBuilderAuthoredSceneBeatManifest *-- StoryBuilderAuthoredBeat
  StoryBuilderAuthoredBeat *-- StoryBuilderTextAlternative
  StoryBuilderAuthoredSceneBeatManifest ..> JsonDocument : parses
  StoryBuilderAuthoredSceneBeatManifest ..> SHA256 : exact-byte digest
```

## Evidence boundary
This is a strict consumer foundation, not yet a StoryBuilder-driven Visualize cinematic. It does not connect authored beat IDs to the local five-beat arrival experience, authorize media playback, or establish that an authored event occurred. A Visualize-specific manifest and an explicit mapping/integration proof are still required.
