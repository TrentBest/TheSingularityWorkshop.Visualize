using System.Security.Cryptography;
using System.Text;
using TheSingularityWorkshop.Visualize;
using Xunit;

namespace TheSingularityWorkshop.Visualize.Tests;

public sealed class StoryBuilderAuthoredSceneBeatManifestTests
{
    private const string Manifest = """
    {
      "schema":"storybuilder.authored-scene-beat.v1",
      "workspaceId":"00000000-0000-4000-8000-000000000001",
      "sceneId":"00000000-0000-4000-8000-000000000002",
      "sceneRevisionId":"00000000-0000-4000-8000-000000000003",
      "sceneRevisionNumber":2,
      "supersedesRevisionId":"00000000-0000-4000-8000-000000000004",
      "title":"Visualization Laboratory",
      "location":null,
      "placeId":null,
      "purpose":"Make the invisible work visible.",
      "captureMode":"beatByBeat",
      "status":"readyForReview",
      "beats":[
        {
          "id":"00000000-0000-4000-8000-000000000005",
          "sequence":1,
          "kind":"action",
          "actorId":null,
          "actorLabel":"Visitor",
          "action":"Arrive at the laboratory threshold.",
          "reaction":null,
          "dialogue":null,
          "poseOrPosition":null,
          "emotionalTone":null,
          "captureNote":null,
          "intent":"Establish the visitor's point of arrival.",
          "intendedDurationMilliseconds":2400,
          "attribution":"StoryBuilder proposal",
          "status":"proposed",
          "eventIds":[],
          "textAlternatives":[
            {
              "id":"00000000-0000-4000-8000-000000000006",
              "kind":"caption",
              "languageTag":"en-US",
              "text":"Welcome to the Visualization Laboratory.",
              "attribution":"StoryBuilder proposal",
              "sourceIds":[]
            },
            {
              "id":"00000000-0000-4000-8000-000000000007",
              "kind":"accessibilityDescription",
              "languageTag":"en-US",
              "text":"A laboratory opens beyond the threshold.",
              "attribution":"StoryBuilder proposal",
              "sourceIds":[]
            }
          ],
          "mediaReferences":[]
        }
      ]
    }
    """;

    [Fact]
    public void Parse_PreservesAuthoredIdentityOrderAlternativesAndExactBytes()
    {
        var bytes = Encoding.UTF8.GetBytes(Manifest);
        var manifest = StoryBuilderAuthoredSceneBeatManifest.Parse(bytes);

        Assert.Equal("00000000-0000-4000-8000-000000000001", manifest.WorkspaceId);
        Assert.Equal("00000000-0000-4000-8000-000000000002", manifest.SceneId);
        Assert.Equal("00000000-0000-4000-8000-000000000003", manifest.SceneRevisionId);
        Assert.Equal(2, manifest.SceneRevisionNumber);
        Assert.Equal("readyForReview", manifest.Status);
        Assert.Single(manifest.Beats);
        Assert.Equal("00000000-0000-4000-8000-000000000005", manifest.Beats[0].Id);
        Assert.Equal(1, manifest.Beats[0].Sequence);
        Assert.Equal("proposed", manifest.Beats[0].Status);
        Assert.Equal(2, manifest.Beats[0].TextAlternatives.Count);
        Assert.Equal("accessibilityDescription", manifest.Beats[0].TextAlternatives[1].Kind);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)), manifest.SourceSha256);
        Assert.Equal(bytes, manifest.CopySourceBytes());
    }

    [Fact]
    public void Parse_RejectsWrongSchemaIdentifier()
    {
        var json = Manifest.Replace(
            "storybuilder.authored-scene-beat.v1",
            "storybuilder.authored-scene-beat.v2",
            StringComparison.Ordinal);

        var error = Assert.Throws<FormatException>(
            () => StoryBuilderAuthoredSceneBeatManifest.Parse(Encoding.UTF8.GetBytes(json)));

        Assert.Contains("$.schema", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsOutOfOrderBeatsInsteadOfSilentlySortingThem()
    {
        var document = System.Text.Json.Nodes.JsonNode.Parse(Manifest)!;
        var beats = document["beats"]!.AsArray();
        beats[0]!["sequence"] = 2;
        var secondBeat = beats[0]!.DeepClone();
        secondBeat["id"] = "00000000-0000-4000-8000-000000000008";
        secondBeat["sequence"] = 1;
        beats.Add(secondBeat);
        var outOfOrder = document.ToJsonString();

        var error = Assert.Throws<FormatException>(
            () => StoryBuilderAuthoredSceneBeatManifest.Parse(Encoding.UTF8.GetBytes(outOfOrder)));

        Assert.Contains("ascending authored order", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsUnknownPropertiesRatherThanSilentlyDiscardingThem()
    {
        var json = Manifest.Replace(
            "\"title\":\"Visualization Laboratory\"",
            "\"title\":\"Visualization Laboratory\",\"inventedField\":true",
            StringComparison.Ordinal);

        var error = Assert.Throws<FormatException>(
            () => StoryBuilderAuthoredSceneBeatManifest.Parse(Encoding.UTF8.GetBytes(json)));

        Assert.Contains("inventedField", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsEmptyInput()
    {
        Assert.Throws<ArgumentException>(
            () => StoryBuilderAuthoredSceneBeatManifest.Parse(ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void Parse_RejectsUnsupportedMediaRightsStatus()
    {
        var document = CreateManifestWithMediaReference();
        document["beats"]![0]!["mediaReferences"]![0]!["rightsStatus"] = "probably-fine";

        var error = Assert.Throws<FormatException>(
            () => StoryBuilderAuthoredSceneBeatManifest.Parse(Encoding.UTF8.GetBytes(document.ToJsonString())));

        Assert.Contains("rightsStatus", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_RejectsMalformedMediaDigestAndNonHttpsLicenseUri()
    {
        var malformedDigest = CreateManifestWithMediaReference();
        malformedDigest["beats"]![0]!["mediaReferences"]![0]!["contentSha256"] = "not-a-digest";
        var digestError = Assert.Throws<FormatException>(
            () => StoryBuilderAuthoredSceneBeatManifest.Parse(Encoding.UTF8.GetBytes(malformedDigest.ToJsonString())));
        Assert.Contains("contentSha256", digestError.Message, StringComparison.Ordinal);

        var insecureLicense = CreateManifestWithMediaReference();
        insecureLicense["beats"]![0]!["mediaReferences"]![0]!["licenseUri"] = "http://example.test/license";
        var licenseError = Assert.Throws<FormatException>(
            () => StoryBuilderAuthoredSceneBeatManifest.Parse(Encoding.UTF8.GetBytes(insecureLicense.ToJsonString())));
        Assert.Contains("licenseUri", licenseError.Message, StringComparison.Ordinal);
    }

    private static System.Text.Json.Nodes.JsonObject CreateManifestWithMediaReference()
    {
        var document = System.Text.Json.Nodes.JsonNode.Parse(Manifest)!.AsObject();
        var media = System.Text.Json.Nodes.JsonNode.Parse("""
        {
          "id":"00000000-0000-4000-8000-000000000008",
          "visualAssetId":"00000000-0000-4000-8000-000000000009",
          "visualAssetRevisionId":"00000000-0000-4000-8000-000000000010",
          "role":"environment reference",
          "usageNote":"Illustrative only.",
          "assetLocation":"assets/lab.webp",
          "mediaType":"image/webp",
          "contentSha256":null,
          "assetSourceIds":[],
          "rightsStatus":"requiresReview",
          "rightsHolder":null,
          "attributionText":null,
          "rightsStatement":null,
          "licenseIdentifier":null,
          "licenseUri":null,
          "rightsEvidenceSourceId":null
        }
        """)!;
        document["beats"]![0]!["mediaReferences"]!.AsArray().Add(media);
        return document;
    }
}
