using System.Text.Json;
using NUnit.Framework;
using UniCortex.Core.Domains;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.Domains;

[TestFixture]
public class JsonOptionsTest
{
    [Test]
    public void Default_WritesNonAsciiAndQuotesAsTheyAre()
    {
        // Arrange
        var entry = new ConsoleLogEntry("敵 'Boss' <spawned> & \"ready\"", "", "Log");

        // Act
        var json = JsonSerializer.Serialize(entry, JsonOptions.Default);

        // Assert
        Assert.That(json, Does.Contain("敵 'Boss' <spawned> & \\\"ready\\\""));
        Assert.That(json, Does.Not.Contain("\\u"));
    }

    [Test]
    public void Default_OutputIsReadBackUnchanged()
    {
        // Arrange
        var entry = new ConsoleLogEntry("line1\nline2\t\"敵\" \\ 😀", "", "Log");

        // Act
        var json = JsonSerializer.Serialize(entry, JsonOptions.Default);
        var readBack = JsonSerializer.Deserialize<ConsoleLogEntry>(json, JsonOptions.Default)!;

        // Assert
        Assert.That(readBack.message, Is.EqualTo(entry.message));
    }

    [Test]
    public void CreateOmittingEmpty_LeavesOutEmptyStringsAndLists_OfNamedFieldsOnly()
    {
        // Arrange
        var options = JsonOptions.CreateOmittingEmpty<GameObjectNode>(nameof(GameObjectNode.children));
        var leaf = new GameObjectNode("", 1, new List<GameObjectNode>(), 0);

        // Act
        var json = JsonSerializer.Serialize(leaf, options);

        // Assert
        // name is empty too, but it was not named.
        Assert.That(json, Is.EqualTo("""{"name":"","instanceId":1,"childCount":0}"""));
    }

    [Test]
    public void CreateOmittingEmpty_WritesNamedFields_ThatAreNotEmpty()
    {
        // Arrange
        var options = JsonOptions.CreateOmittingEmpty<ConsoleLogEntry>(nameof(ConsoleLogEntry.stackTrace));
        var entry = new ConsoleLogEntry("message", "at Foo.Bar()", "Error");

        // Act
        var json = JsonSerializer.Serialize(entry, options);

        // Assert
        Assert.That(json, Is.EqualTo("""{"message":"message","stackTrace":"at Foo.Bar()","type":"Error"}"""));
    }
}
