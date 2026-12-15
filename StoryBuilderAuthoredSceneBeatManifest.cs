using System.Security.Cryptography;
using System.Text.Json;

namespace TheSingularityWorkshop.Visualize;

/// <summary>
/// A read-only projection of StoryBuilder's authored-scene/beat v1 manifest.
/// </summary>
/// <remarks>
/// This adapter retains the exact exported bytes and their SHA-256 digest. It maps authored
/// identity, order, intent, timing, and text alternatives only; it does not interpret beats as
/// renderer commands, playback instructions, accepted canon, or runtime evidence.
/// The canonical JSON Schema remains the normative full-contract validator.
/// </remarks>
public sealed class StoryBuilderAuthoredSceneBeatManifest
{
    private readonly byte[] _sourceBytes;

    private StoryBuilderAuthoredSceneBeatManifest(
        byte[] sourceBytes,
        string workspaceId,
        string sceneId,
        string sceneRevisionId,
        int sceneRevisionNumber,
        string title,
        string? purpose,
        string status,
        IReadOnlyList<StoryBuilderAuthoredBeat> beats)
    {
        _sourceBytes = sourceBytes;
        WorkspaceId = workspaceId;
        SceneId = sceneId;
        SceneRevisionId = sceneRevisionId;
        SceneRevisionNumber = sceneRevisionNumber;
        Title = title;
        Purpose = purpose;
        Status = status;
        Beats = beats;
        SourceSha256 = Convert.ToHexString(SHA256.HashData(sourceBytes));
    }

    /// <summary>Gets the StoryBuilder workspace identity.</summary>
    public string WorkspaceId { get; }

    /// <summary>Gets the logical scene identity.</summary>
    public string SceneId { get; }

    /// <summary>Gets the exact authored scene revision identity.</summary>
    public string SceneRevisionId { get; }

    /// <summary>Gets the positive authored revision number.</summary>
    public int SceneRevisionNumber { get; }

    /// <summary>Gets the authored scene title.</summary>
    public string Title { get; }

    /// <summary>Gets the optional authored purpose.</summary>
    public string? Purpose { get; }

    /// <summary>Gets the author-declared scene status; this is not acceptance or runtime proof.</summary>
    public string Status { get; }

    /// <summary>Gets beats in the exact authored sequence supplied by the manifest.</summary>
    public IReadOnlyList<StoryBuilderAuthoredBeat> Beats { get; }

    /// <summary>Gets the uppercase hexadecimal SHA-256 digest of the exact input bytes.</summary>
    public string SourceSha256 { get; }

    /// <summary>Gets a defensive copy of the exact exported JSON bytes.</summary>
    public byte[] CopySourceBytes() => _sourceBytes.ToArray();

    /// <summary>Parses the stable v1 envelope and preserves its exact source bytes.</summary>
    /// <exception cref="FormatException">The manifest is malformed or violates the consumer invariants.</exception>
    public static StoryBuilderAuthoredSceneBeatManifest Parse(ReadOnlySpan<byte> source)
    {
        if (source.IsEmpty)
            throw new ArgumentException("A non-empty StoryBuilder manifest is required.", nameof(source));

        var bytes = source.ToArray();
        try
        {
            using var document = JsonDocument.Parse(bytes);
            var root = document.RootElement;
            RequireKind(root, JsonValueKind.Object, "$");
            RequireProperties(root,
                "$", "schema", "workspaceId", "sceneId", "sceneRevisionId", "sceneRevisionNumber",
                "supersedesRevisionId", "title", "location", "placeId", "purpose", "captureMode", "status", "beats");

            if (ReadString(root, "schema", "$") != "storybuilder.authored-scene-beat.v1")
                throw Invalid("$.schema", "expected storybuilder.authored-scene-beat.v1");

            var workspaceId = ReadGuid(root, "workspaceId", "$");
            var sceneId = ReadGuid(root, "sceneId", "$");
            var revisionId = ReadGuid(root, "sceneRevisionId", "$");
            var revision = ReadInt32(root, "sceneRevisionNumber", "$");
            if (revision < 1)
                throw Invalid("$.sceneRevisionNumber", "must be at least 1");

            ReadNullableGuid(root, "supersedesRevisionId", "$");
            var title = ReadString(root, "title", "$");
            var purpose = ReadNullableString(root, "purpose", "$");
            var status = ReadString(root, "status", "$");
            if (status is not ("sketch" or "inProgress" or "readyForReview" or "accepted" or "archived"))
                throw Invalid("$.status", "is not a supported StoryBuilder scene status");
            var captureMode = ReadString(root, "captureMode", "$");
            if (captureMode is not ("freeform" or "played" or "beatByBeat" or "poseSequence" or "claymation"))
                throw Invalid("$.captureMode", "is not a supported StoryBuilder capture mode");
            _ = ReadNullableString(root, "location", "$");
            _ = ReadNullableGuid(root, "placeId", "$");

            var beatsElement = root.GetProperty("beats");
            RequireKind(beatsElement, JsonValueKind.Array, "$.beats");
            var beats = new List<StoryBuilderAuthoredBeat>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sequences = new HashSet<int>();
            var previousSequence = 0;

            foreach (var beat in beatsElement.EnumerateArray())
            {
                var path = $"$.beats[{beats.Count}]";
                RequireKind(beat, JsonValueKind.Object, path);
                RequireProperties(beat, path,
                    "id", "sequence", "kind", "actorId", "actorLabel", "action", "reaction", "dialogue",
                    "poseOrPosition", "emotionalTone", "captureNote", "intent", "intendedDurationMilliseconds",
                    "attribution", "status", "eventIds", "textAlternatives", "mediaReferences");

                var id = ReadGuid(beat, "id", path);
                var sequence = ReadInt32(beat, "sequence", path);
                if (sequence < 1 || !sequences.Add(sequence))
                    throw Invalid(path + ".sequence", "must be positive and unique");
                if (sequence <= previousSequence)
                    throw Invalid(path + ".sequence", "beats must be supplied in ascending authored order");
                previousSequence = sequence;
                if (!ids.Add(id))
                    throw Invalid(path + ".id", "beat identities must be unique");

                var kind = ReadString(beat, "kind", path);
                if (kind is not ("action" or "reaction" or "dialogue" or "pose" or "transition" or "narration"))
                    throw Invalid(path + ".kind", "is not a supported StoryBuilder beat kind");
                var intent = ReadNullableString(beat, "intent", path);
                var duration = ReadNullableInt32(beat, "intendedDurationMilliseconds", path);
                if (duration is <= 0)
                    throw Invalid(path + ".intendedDurationMilliseconds", "must be positive when supplied");
                var beatStatus = ReadString(beat, "status", path);
                _ = ReadNullableGuid(beat, "actorId", path);
                _ = ReadNullableString(beat, "actorLabel", path);
                _ = ReadNullableString(beat, "action", path);
                _ = ReadNullableString(beat, "reaction", path);
                _ = ReadNullableString(beat, "dialogue", path);
                _ = ReadNullableString(beat, "poseOrPosition", path);
                _ = ReadNullableString(beat, "emotionalTone", path);
                _ = ReadNullableString(beat, "captureNote", path);
                _ = ReadString(beat, "attribution", path);
                ReadGuidArray(beat, "eventIds", path);
                ValidateMediaReferences(beat, path);
                var alternatives = ReadTextAlternatives(beat, path);
                beats.Add(new StoryBuilderAuthoredBeat(id, sequence, kind, intent, duration, beatStatus, alternatives));
            }

            return new StoryBuilderAuthoredSceneBeatManifest(
                bytes, workspaceId, sceneId, revisionId, revision, title, purpose, status,
                Array.AsReadOnly(beats.ToArray()));
        }
        catch (JsonException exception)
        {
            throw new FormatException("The StoryBuilder authored-scene/beat manifest is not valid JSON.", exception);
        }
    }

    private static IReadOnlyList<StoryBuilderTextAlternative> ReadTextAlternatives(JsonElement beat, string path)
    {
        var element = beat.GetProperty("textAlternatives");
        RequireKind(element, JsonValueKind.Array, path + ".textAlternatives");
        var result = new List<StoryBuilderTextAlternative>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in element.EnumerateArray())
        {
            var itemPath = $"{path}.textAlternatives[{result.Count}]";
            RequireKind(item, JsonValueKind.Object, itemPath);
            RequireProperties(item, itemPath, "id", "kind", "languageTag", "text", "attribution", "sourceIds");
            var id = ReadGuid(item, "id", itemPath);
            if (!ids.Add(id))
                throw Invalid(itemPath + ".id", "text alternative identities must be unique within the beat");
            var kind = ReadString(item, "kind", itemPath);
            if (kind is not ("caption" or "transcript" or "accessibilityDescription"))
                throw Invalid(itemPath + ".kind", "is not a supported text alternative kind");
            var language = ReadString(item, "languageTag", itemPath);
            var text = ReadString(item, "text", itemPath);
            var attribution = ReadString(item, "attribution", itemPath);
            ReadGuidArray(item, "sourceIds", itemPath);
            result.Add(new StoryBuilderTextAlternative(id, kind, language, text, attribution));
        }
        return Array.AsReadOnly(result.ToArray());
    }

    private static void ValidateMediaReferences(JsonElement beat, string path)
    {
        var element = beat.GetProperty("mediaReferences");
        RequireKind(element, JsonValueKind.Array, path + ".mediaReferences");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var index = 0;
        foreach (var item in element.EnumerateArray())
        {
            var itemPath = $"{path}.mediaReferences[{index++}]";
            RequireKind(item, JsonValueKind.Object, itemPath);
            RequireProperties(item, itemPath,
                "id", "visualAssetId", "visualAssetRevisionId", "role", "usageNote", "assetLocation",
                "mediaType", "contentSha256", "assetSourceIds", "rightsStatus", "rightsHolder",
                "attributionText", "rightsStatement", "licenseIdentifier", "licenseUri", "rightsEvidenceSourceId");
            var id = ReadGuid(item, "id", itemPath);
            if (!ids.Add(id))
                throw Invalid(itemPath + ".id", "media reference identities must be unique within the beat");
            _ = ReadGuid(item, "visualAssetId", itemPath);
            _ = ReadGuid(item, "visualAssetRevisionId", itemPath);
            _ = ReadString(item, "role", itemPath);
            _ = ReadNullableString(item, "usageNote", itemPath);
            _ = ReadString(item, "assetLocation", itemPath);
            _ = ReadString(item, "mediaType", itemPath);
            var contentSha256 = ReadNullableString(item, "contentSha256", itemPath);
            if (contentSha256 is not null &&
                (contentSha256.Length != 64 || !contentSha256.All(Uri.IsHexDigit)))
                throw Invalid(itemPath + ".contentSha256", "must be a 64-character hexadecimal SHA-256 digest or null");
            ReadGuidArray(item, "assetSourceIds", itemPath);
            var rightsStatus = ReadString(item, "rightsStatus", itemPath);
            if (rightsStatus is not ("unspecified" or "requiresReview" or "documentedPermission" or "licensed" or "publicDomainClaim" or "restricted"))
                throw Invalid(itemPath + ".rightsStatus", "is not a supported StoryBuilder rights status");
            _ = ReadNullableString(item, "rightsHolder", itemPath);
            _ = ReadNullableString(item, "attributionText", itemPath);
            _ = ReadNullableString(item, "rightsStatement", itemPath);
            _ = ReadNullableString(item, "licenseIdentifier", itemPath);
            var licenseUri = ReadNullableString(item, "licenseUri", itemPath);
            if (licenseUri is not null &&
                (!Uri.TryCreate(licenseUri, UriKind.Absolute, out var parsedUri) ||
                 parsedUri.Scheme != Uri.UriSchemeHttps))
                throw Invalid(itemPath + ".licenseUri", "must be an absolute HTTPS URI or null");
            _ = ReadNullableGuid(item, "rightsEvidenceSourceId", itemPath);
        }
    }

    private static void ReadGuidArray(JsonElement parent, string name, string path)
    {
        var element = parent.GetProperty(name);
        RequireKind(element, JsonValueKind.Array, path + "." + name);
        foreach (var item in element.EnumerateArray())
            if (item.ValueKind != JsonValueKind.String || !Guid.TryParse(item.GetString(), out _))
                throw Invalid(path + "." + name, "must contain UUID strings");
    }

    private static string ReadGuid(JsonElement parent, string name, string path)
    {
        var value = ReadString(parent, name, path);
        return Guid.TryParse(value, out _) ? value : throw Invalid(path + "." + name, "must be a UUID");
    }

    private static string? ReadNullableGuid(JsonElement parent, string name, string path)
    {
        var element = parent.GetProperty(name);
        if (element.ValueKind == JsonValueKind.Null)
            return null;
        if (element.ValueKind != JsonValueKind.String || !Guid.TryParse(element.GetString(), out _))
            throw Invalid(path + "." + name, "must be a UUID or null");
        return element.GetString();
    }

    private static string ReadString(JsonElement parent, string name, string path)
    {
        var element = parent.GetProperty(name);
        if (element.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(element.GetString()))
            throw Invalid(path + "." + name, "must be a non-empty string");
        return element.GetString()!;
    }

    private static string? ReadNullableString(JsonElement parent, string name, string path)
    {
        var element = parent.GetProperty(name);
        if (element.ValueKind == JsonValueKind.Null)
            return null;
        if (element.ValueKind != JsonValueKind.String)
            throw Invalid(path + "." + name, "must be a string or null");
        return element.GetString();
    }

    private static int ReadInt32(JsonElement parent, string name, string path)
    {
        var element = parent.GetProperty(name);
        if (!element.TryGetInt32(out var value))
            throw Invalid(path + "." + name, "must be a 32-bit integer");
        return value;
    }

    private static int? ReadNullableInt32(JsonElement parent, string name, string path)
    {
        var element = parent.GetProperty(name);
        if (element.ValueKind == JsonValueKind.Null)
            return null;
        if (!element.TryGetInt32(out var value))
            throw Invalid(path + "." + name, "must be an integer or null");
        return value;
    }

    private static void RequireKind(JsonElement element, JsonValueKind kind, string path)
    {
        if (element.ValueKind != kind)
            throw Invalid(path, $"must be {kind}");
    }

    private static void RequireProperties(JsonElement element, string path, params string[] names)
    {
        var allowed = new HashSet<string>(names, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
                throw Invalid(path + "." + property.Name, "is not defined by the v1 contract");
            if (!seen.Add(property.Name))
                throw Invalid(path + "." + property.Name, "must not be duplicated");
        }
        foreach (var name in names)
            if (!seen.Contains(name))
                throw Invalid(path + "." + name, "is required by the v1 contract");
    }

    private static FormatException Invalid(string path, string message) =>
        new($"Invalid StoryBuilder authored-scene/beat manifest at {path}: {message}.");
}

/// <summary>One StoryBuilder-authored beat projected without assigning runtime behavior.</summary>
public sealed record StoryBuilderAuthoredBeat(
    string Id,
    int Sequence,
    string Kind,
    string? Intent,
    int? IntendedDurationMilliseconds,
    string Status,
    IReadOnlyList<StoryBuilderTextAlternative> TextAlternatives);

/// <summary>A caption, transcript, or accessibility-description alternative authored in StoryBuilder.</summary>
public sealed record StoryBuilderTextAlternative(
    string Id,
    string Kind,
    string LanguageTag,
    string Text,
    string Attribution);
