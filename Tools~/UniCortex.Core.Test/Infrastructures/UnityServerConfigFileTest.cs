using NUnit.Framework;
using UniCortex.Core.Infrastructures;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class UnityServerConfigFileTest
{
    private string _directory = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "UnityServerConfigFileTest", Path.GetRandomFileName());
        Directory.CreateDirectory(_directory);
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_directory, true);
    }

    [Test]
    public void OpenRead_LetsEditorReplaceFileWhileOpen()
    {
        // Arrange
        // The Editor writes a new token to a temporary file and replaces config.json with it.
        var path = Path.Combine(_directory, "config.json");
        File.WriteAllText(path, "{\"serverUrl\":\"http://127.0.0.1:1\",\"token\":\"old\"}");
        File.WriteAllText(path + ".tmp", "{\"serverUrl\":\"http://127.0.0.1:1\",\"token\":\"new\"}");

        // Act
        using (UnityServerConfigFile.OpenRead(path))
        {
            File.Replace(path + ".tmp", path, null);
        }

        // Assert
        Assert.That(UnityServerConfigFile.Read(path)?.token, Is.EqualTo("new"));
    }
}
