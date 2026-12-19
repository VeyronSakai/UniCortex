using NUnit.Framework;
using UniCortex.Core.Infrastructures;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class ControlCharacterFilteringTextWriterTest
{
    // The values are not test case arguments: a test name with control characters is not discovered.
    private static readonly (string Value, string Expected)[] s_cases =
    {
        ("\u001b]52;c;ZWNobyBoaQ==\u0007", "\uFFFD]52;c;ZWNobyBoaQ==\uFFFD"),
        ("\u001b[2J\u009b31m", "\uFFFD[2J\uFFFD31m"),
        ("a\u0000b\u007fc", "a\uFFFDb\uFFFDc"),
    };

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void Write_ReplacesControlCharacters(int caseIndex)
    {
        // Arrange
        var (value, expected) = s_cases[caseIndex];
        var inner = new StringWriter();
        var writer = new ControlCharacterFilteringTextWriter(inner);

        // Act
        writer.Write(value);
        writer.Write(value.ToCharArray(), 0, value.Length);
        writer.Write(value[0]);

        // Assert
        Assert.That(inner.ToString(), Is.EqualTo(expected + expected + expected[0]));
    }

    [Test]
    public void WriteLine_KeepsTabsLineBreaksAndOtherText()
    {
        // Arrange
        var inner = new StringWriter { NewLine = "\n" };
        var writer = new ControlCharacterFilteringTextWriter(inner) { NewLine = "\r\n" };
        const string value = "Name:\tカメラ \"Main\"\n{\"a\":1}";

        // Act
        writer.WriteLine(value);

        // Assert
        Assert.That(inner.ToString(), Is.EqualTo(value + "\r\n"));
    }
}
