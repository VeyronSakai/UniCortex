using System.Text.Json;
using NUnit.Framework;
using UniCortex.Core.Test.Fixtures;

namespace UniCortex.Core.Test.UseCases;

[TestFixture]
public class CSharpUseCaseTest
{
    private const string TestScenePath = "Assets/Scenes/CSharpUseCaseTestScene.unity";

    private UnityEditorFixture _fixture = null!;

    [OneTimeSetUp]
    public async ValueTask OneTimeSetUp()
    {
        _fixture = await UnityEditorFixture.CreateAsync();
    }

    [SetUp]
    public async ValueTask SetUp()
    {
        await _fixture.SceneUseCase.CreateAsync(TestScenePath, CancellationToken.None);
        await _fixture.AssetUseCase.RefreshAsync(CancellationToken.None);
        await _fixture.EditorUseCase.SaveAsync(CancellationToken.None);
    }

    [TearDown]
    public async ValueTask TearDown()
    {
        // Discard the test's changes: open_scene fails while a scene has unsaved changes.
        await _fixture.SceneUseCase.DiscardChangesAsync(CancellationToken.None);
        await _fixture.SceneUseCase.OpenAsync(TestConstants.SampleScenePath, CancellationToken.None);
        UnityEditorFixture.DeleteAssetFile(TestScenePath);
    }

    [Test]
    public async ValueTask Execute_ReturnsValueAndLogs()
    {
        // Act
        var json = await _fixture.CSharpUseCase.ExecuteAsync(
            "Debug.Log(\"CSharpUseCaseTest\");\nreturn Application.unityVersion.Length > 0;", CancellationToken.None);

        // Assert
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.That(root.GetProperty("result").GetBoolean(), Is.True);
        Assert.That(root.GetProperty("resultType").GetString(), Is.EqualTo("System.Boolean"));
        var log = root.GetProperty("logs").EnumerateArray().Single();
        Assert.That(log.GetProperty("type").GetString(), Is.EqualTo("Log"));
        Assert.That(log.GetProperty("message").GetString(), Is.EqualTo("CSharpUseCaseTest"));
    }

    [Test]
    public async ValueTask Execute_ReturnsUnityObjectThatOneUndoRemoves()
    {
        // Arrange
        const string code = """
                            var first = new GameObject("CSharpUseCaseTestObject");
                            Undo.RegisterCreatedObjectUndo(first, "Create first");
                            Undo.RegisterCreatedObjectUndo(new GameObject("CSharpUseCaseTestObject"), "Create second");
                            return first;
                            """;

        // Act
        var json = await _fixture.CSharpUseCase.ExecuteAsync(code, CancellationToken.None);
        await _fixture.EditorUseCase.UndoAsync(CancellationToken.None);

        // Assert
        using var document = JsonDocument.Parse(json);
        var result = document.RootElement.GetProperty("result");
        Assert.That(result.GetProperty("name").GetString(), Is.EqualTo("CSharpUseCaseTestObject"));
        Assert.That(result.GetProperty("type").GetString(), Is.EqualTo("UnityEngine.GameObject"));
        Assert.That(result.GetProperty("instanceId").GetInt32(), Is.Not.Zero);
        var remaining = await _fixture.CSharpUseCase.ExecuteAsync(
            "return Object.FindObjectsOfType<GameObject>().Count(go => go.name == \"CSharpUseCaseTestObject\");",
            CancellationToken.None);
        Assert.That(remaining, Does.Contain("\"result\":0,"));
    }

    [Test]
    public void Execute_ThrowsWithCompileErrors_WhenCodeDoesNotCompile()
    {
        // Act & Assert
        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _fixture.CSharpUseCase.ExecuteAsync("var value = 1;\nMissing();", CancellationToken.None));
        Assert.That(exception!.Message, Does.Contain("(2,1): error CS0103:"));
    }

    [Test]
    public void Execute_ThrowsWithExceptionAndLogs_WhenCodeThrows()
    {
        // Act & Assert
        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _fixture.CSharpUseCase.ExecuteAsync(
                "Debug.Log(\"CSharpUseCaseTest before\");\nthrow new InvalidOperationException(\"Boom\");",
                CancellationToken.None));
        Assert.That(exception!.Message, Does.Contain("System.InvalidOperationException: Boom"));
        Assert.That(exception.Message, Does.Contain("[Log] CSharpUseCaseTest before"));
    }
}
