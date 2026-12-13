using NUnit.Framework;
using UniCortex.Core.Infrastructures;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class UnityServerTokenProviderTest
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
    public void GetToken_ReturnsTokenInConfigFile()
    {
        // Arrange
        WriteConfig("{\"server_url\":\"http://localhost:54321\",\"token\":\"file-token\"}");

        // Act
        var result = UnityServerTokenProvider.GetToken(null, _projectPath);

        // Assert
        Assert.That(result, Is.EqualTo("file-token"));
    }

    [Test]
    public void GetToken_PrefersEnvironmentToken()
    {
        // Arrange
        WriteConfig("{\"server_url\":\"http://localhost:54321\",\"token\":\"file-token\"}");

        // Act
        var result = UnityServerTokenProvider.GetToken("environment-token", _projectPath);

        // Assert
        Assert.That(result, Is.EqualTo("environment-token"));
    }

    [Test]
    public void GetToken_ReturnsNull_WhenConfigFileDoesNotExist()
    {
        // Act
        var result = UnityServerTokenProvider.GetToken(null, _projectPath);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void GetToken_ReturnsNull_WhenNeitherIsSet()
    {
        // Act
        var result = UnityServerTokenProvider.GetToken(null, null);

        // Assert
        Assert.That(result, Is.Null);
    }

    private void WriteConfig(string json)
    {
        File.WriteAllText(UnityServerConfigFile.GetPath(_projectPath), json);
    }
}
