using NUnit.Framework;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.Domains;

[TestFixture]
public class UniCortexSignatureTest
{
    [Test]
    public void CreateNonce_ReturnsNew128BitHexValueEveryTime()
    {
        // Act
        var first = UniCortexSignature.CreateNonce();
        var second = UniCortexSignature.CreateNonce();

        // Assert
        Assert.That(first, Does.Match("^[0-9a-f]{32}$"));
        Assert.That(second, Is.Not.EqualTo(first));
    }

    [Test]
    public void SignRequest_DiffersFromSignResponse_ForSameNonceAndBody()
    {
        // Arrange
        // A response signature must not be usable as the signature of a request, or the other way round.
        var body = "{}"u8.ToArray();

        // Act
        var request = UniCortexSignature.SignRequest("token", "nonce", "GET", "/ping",
            UniCortexSignature.HashBody(body));
        var response = UniCortexSignature.SignResponse("token", "nonce", 200, body);

        // Assert
        Assert.That(request, Is.Not.EqualTo(response));
    }

    [Test]
    public void HashBody_ReturnsSha256AsLowercaseHex()
    {
        // Act
        var hash = UniCortexSignature.HashBody("abc"u8.ToArray());

        // Assert
        Assert.That(hash, Is.EqualTo("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"));
    }

    [TestCase("abc", "abc", true)]
    [TestCase("abc", "abd", false)]
    [TestCase("abc", "abcd", false)]
    [TestCase(null, "abc", false)]
    public void AreEqual_ComparesWholeValues(string? a, string b, bool expected)
    {
        // Act
        var result = UniCortexSignature.AreEqual(a!, b);

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }
}
