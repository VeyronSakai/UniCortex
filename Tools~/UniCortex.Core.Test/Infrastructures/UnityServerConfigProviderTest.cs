using NUnit.Framework;
using UniCortex.Core.Infrastructures;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class UnityServerConfigProviderTest
{
    private string _projectPath = "";

    [SetUp]
    public void SetUp()
    {
        _projectPath = Path.Combine(Path.GetTempPath(), $"UniCortexTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(_projectPath, "Library", "UniCortex"));
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_projectPath, recursive: true);
    }

    [Test]
    public void GetConfig_ReturnsServerUrlAndTokenInConfigFile()
    {
        // Arrange
        WriteConfig("{\"serverUrl\":\"http://127.0.0.1:54321\",\"token\":\"file-token\"}");

        // Act
        var result = UnityServerConfigProvider.GetConfig(_projectPath);

        // Assert
        Assert.That(result?.serverUrl, Is.EqualTo("http://127.0.0.1:54321"));
        Assert.That(result?.token, Is.EqualTo("file-token"));
    }

    [Test]
    public void GetConfig_ReturnsNull_WhenConfigFileDoesNotExist()
    {
        // Act
        var result = UnityServerConfigProvider.GetConfig(_projectPath);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void GetConfig_ReturnsNull_WhenProjectPathIsNotSet()
    {
        // Act
        var result = UnityServerConfigProvider.GetConfig(null);

        // Assert
        Assert.That(result, Is.Null);
    }

    private void WriteConfig(string json)
    {
        File.WriteAllText(UnityServerConfigFile.GetPath(_projectPath), json);
    }
}
