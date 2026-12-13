using NUnit.Framework;
using UniCortex.Core.Infrastructures;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class UnityServerUrlProviderTest
{
    [Test]
    public void IsIPv4LoopbackHttpUrl_ReturnsTrue_ForHttpUrlOf127001()
    {
        // Act
        var result = UnityServerUrlProvider.IsIPv4LoopbackHttpUrl("http://127.0.0.1:54321");

        // Assert
        Assert.That(result, Is.True);
    }

    [TestCase("http://localhost:54321")]
    [TestCase("http://[::1]:54321")]
    [TestCase("http://example.com:54321")]
    [TestCase("http://192.168.0.10:54321")]
    [TestCase("https://127.0.0.1:54321")]
    [TestCase("file:///tmp/socket")]
    [TestCase("127.0.0.1:54321")]
    [TestCase("not a url")]
    public void IsIPv4LoopbackHttpUrl_ReturnsFalse_ForOtherUrls(string url)
    {
        // Act
        var result = UnityServerUrlProvider.IsIPv4LoopbackHttpUrl(url);

        // Assert
        Assert.That(result, Is.False);
    }
}
