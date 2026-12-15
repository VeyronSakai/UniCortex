using NUnit.Framework;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class ConsoleUseCaseUnitTest
{
    [Test]
    public async ValueTask GetLogsAsync_LeavesOutEmptyStackTraces()
    {
        // Arrange
        // The Editor writes an empty stack trace for every entry unless stack traces were asked for.
        var client = new FakeUnityEditorClient(new ConsoleLogEntry("Loaded 'Stage 1'", "", "Log"),
            new ConsoleLogEntry("NullReferenceException", "at Enemy.Update()", "Error"));
        var useCase = new ConsoleUseCase(client);

        // Act
        var json = await useCase.GetLogsAsync(cancellationToken: CancellationToken.None);

        // Assert
        Assert.That(json, Is.EqualTo(
            """{"logs":[{"message":"Loaded 'Stage 1'","type":"Log"},""" +
            """{"message":"NullReferenceException","stackTrace":"at Enemy.Update()","type":"Error"}]}"""));
    }

    [Test]
    public async ValueTask GetLogsAsync_KeepsLogsField_WhenThereAreNoLogs()
    {
        // Arrange
        var client = new FakeUnityEditorClient();
        var useCase = new ConsoleUseCase(client);

        // Act
        var json = await useCase.GetLogsAsync(cancellationToken: CancellationToken.None);

        // Assert
        Assert.That(json, Is.EqualTo("""{"logs":[]}"""));
    }

    private sealed class FakeUnityEditorClient(params ConsoleLogEntry[] logs) : IUnityEditorClient
    {
        public ValueTask WaitForServerAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask<TRes> PostAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            throw new InvalidOperationException("Unexpected PostAsync call.");
        }

        public ValueTask<TRes> GetAsync<TReq, TRes>(string route, TReq? request = null,
            CancellationToken cancellationToken = default) where TReq : class
        {
            if (typeof(TRes) == typeof(GetConsoleLogsResponse))
            {
                object response = new GetConsoleLogsResponse(logs.ToList());
                return new ValueTask<TRes>((TRes)response);
            }

            throw new InvalidOperationException("Unexpected GetAsync call.");
        }
    }
}
