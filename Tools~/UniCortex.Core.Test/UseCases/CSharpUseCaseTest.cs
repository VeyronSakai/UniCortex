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
    public async ValueTask Execute_ReturnsReturnedStringAndLogs()
    {
        // Act
        var output = await _fixture.CSharpUseCase.ExecuteAsync(
            "Debug.Log(\"CSharpUseCaseTest\");\nreturn SceneManager.GetActiveScene().path;", CancellationToken.None);

        // Assert
        Assert.That(output, Is.EqualTo($"{TestScenePath}\n\nLogs:\n[Log] CSharpUseCaseTest"));
    }

    [Test]
    public async ValueTask Execute_SaysSo_WhenCodeReturnsNothing()
    {
        // Act
        var output = await _fixture.CSharpUseCase.ExecuteAsync("var value = 1;", CancellationToken.None);

        // Assert
        Assert.That(output, Is.EqualTo("The code ran and returned nothing."));
    }

    [Test]
    public async ValueTask Execute_RunsCodeThatOneUndoReverts()
    {
        // Arrange
        const string countCode =
            "return Object.FindObjectsOfType<GameObject>().Count(go => go.name == \"CSharpUseCaseTestObject\")" +
            ".ToString();";
        const string createCode =
            "Undo.RegisterCreatedObjectUndo(new GameObject(\"CSharpUseCaseTestObject\"), \"Create first\");\n" +
            "Undo.RegisterCreatedObjectUndo(new GameObject(\"CSharpUseCaseTestObject\"), \"Create second\");";

        // Act
        await _fixture.CSharpUseCase.ExecuteAsync(createCode, CancellationToken.None);
        var countBeforeUndo = await _fixture.CSharpUseCase.ExecuteAsync(countCode, CancellationToken.None);
        await _fixture.EditorUseCase.UndoAsync(CancellationToken.None);
        var countAfterUndo = await _fixture.CSharpUseCase.ExecuteAsync(countCode, CancellationToken.None);

        // Assert
        Assert.That(countBeforeUndo, Is.EqualTo("2"));
        Assert.That(countAfterUndo, Is.EqualTo("0"));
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
