using NUnit.Framework;
using UniCortex.Core.UseCases;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class CSharpUseCaseUnitTest
{
    [Test]
    public void FormatResult_WritesReturnedStringThenLogs()
    {
        // Arrange
        var response = new ExecuteCSharpResponse("Main Camera", [new CSharpLogEntry("Log", "Found 1 camera")], "");

        // Act
        var text = CSharpUseCase.FormatResult(response);

        // Assert
        Assert.That(text, Is.EqualTo("Main Camera\n\nLogs:\n[Log] Found 1 camera"));
    }

    [Test]
    public void FormatResult_SaysHowManyLogsWereLeftOut()
    {
        // Arrange
        var response = new ExecuteCSharpResponse("",
            [new CSharpLogEntry("Log", "line 3"), new CSharpLogEntry("Warning", "line 4")], "", omittedLogCount: 3);

        // Act
        var text = CSharpUseCase.FormatResult(response);

        // Assert
        Assert.That(text, Is.EqualTo(
            "Logs (the last 2 of 5; the Console has the earlier ones: get_console_logs, CLI: console logs):\n" +
            "[Log] line 3\n[Warning] line 4"));
    }

    [Test]
    public void FormatResult_SaysThatNothingWasReturned_WhenThereIsNoResultAndNoLog()
    {
        // Arrange
        var response = new ExecuteCSharpResponse("", [], "");

        // Act
        var text = CSharpUseCase.FormatResult(response);

        // Assert
        Assert.That(text, Is.EqualTo("The code ran and returned nothing."));
    }

    [Test]
    public void FormatException_WritesExceptionThenLogsBeforeIt()
    {
        // Arrange
        var response = new ExecuteCSharpResponse("", [new CSharpLogEntry("Log", "before")],
            "System.InvalidOperationException: Boom", omittedLogCount: 7);

        // Act
        var text = CSharpUseCase.FormatException(response);

        // Assert
        Assert.That(text, Is.EqualTo(
            "The code threw an exception:\nSystem.InvalidOperationException: Boom\n\n" +
            "Logs before the exception (the last 1 of 8; the Console has the earlier ones: get_console_logs, " +
            "CLI: console logs):\n[Log] before"));
    }
}
