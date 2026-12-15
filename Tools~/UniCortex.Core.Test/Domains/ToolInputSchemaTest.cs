using System.Text.Json;
using NUnit.Framework;
using UniCortex.Core.Domains;

namespace UniCortex.Core.Test.Domains;

[TestFixture]
public class ToolInputSchemaTest
{
    [Test]
    public void Compact_RemovesNullFromOptionalParameter()
    {
        // Arrange
        var schema = Parse("""
            {"type":"object","properties":{"depth":{"description":"Levels.","type":["integer","null"],"default":null}}}
            """);

        // Act
        var compact = ToolInputSchema.Compact(schema);

        // Assert
        Assert.That(compact.GetRawText(), Is.EqualTo(
            """{"type":"object","properties":{"depth":{"description":"Levels.","type":"integer"}}}"""));
    }

    [Test]
    public void Compact_RemovesNullFromArrayItems()
    {
        // Arrange
        var schema = Parse("""
            {"type":"object","properties":{"names":{"type":["array","null"],"items":{"type":["string","null"]},"default":null}}}
            """);

        // Act
        var compact = ToolInputSchema.Compact(schema);

        // Assert
        Assert.That(compact.GetRawText(), Is.EqualTo(
            """{"type":"object","properties":{"names":{"type":"array","items":{"type":"string"}}}}"""));
    }

    [Test]
    public void Compact_KeepsRequiredParametersAndOtherDefaults()
    {
        // Arrange
        const string json =
            """{"type":"object","properties":{"button":{"type":"string","default":"left"},"index":{"type":"integer","default":0}},"required":["index"]}""";

        // Act
        var compact = ToolInputSchema.Compact(Parse(json));

        // Assert
        Assert.That(compact.GetRawText(), Is.EqualTo(json));
    }

    [Test]
    public void Compact_KeepsTheOtherTypes_WhenMoreThanOneRemains()
    {
        // Arrange
        var schema = Parse("""{"type":"object","properties":{"value":{"type":["string","number","null"]}}}""");

        // Act
        var compact = ToolInputSchema.Compact(schema);

        // Assert
        Assert.That(compact.GetRawText(), Is.EqualTo(
            """{"type":"object","properties":{"value":{"type":["string","number"]}}}"""));
    }

    [Test]
    public void Compact_KeepsATypeList_ThatHasNullOnly()
    {
        // Arrange
        var schema = Parse("""{"type":"object","properties":{"value":{"type":["null"]}}}""");

        // Act
        var compact = ToolInputSchema.Compact(schema);

        // Assert
        Assert.That(compact.GetRawText(), Is.EqualTo(
            """{"type":"object","properties":{"value":{"type":["null"]}}}"""));
    }

    [Test]
    public void Compact_ShortensSchemasNestedInArrays()
    {
        // Arrange
        var schema = Parse("""{"anyOf":[{"type":["string","null"],"default":null},{"type":"integer"}]}""");

        // Act
        var compact = ToolInputSchema.Compact(schema);

        // Assert
        Assert.That(compact.GetRawText(), Is.EqualTo("""{"anyOf":[{"type":"string"},{"type":"integer"}]}"""));
    }

    private static JsonElement Parse(string json)
    {
        return JsonSerializer.Deserialize<JsonElement>(json);
    }
}
