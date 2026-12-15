using Microsoft.CodeAnalysis;
using NUnit.Framework;
using UniCortex.Core.Infrastructures;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class CSharpScriptReferenceCacheTest
{
    // Two assemblies of this test process with different sizes, to copy into the test directory.
    private static readonly string s_assemblyFile = typeof(object).Assembly.Location;
    private static readonly string s_otherAssemblyFile = typeof(Enumerable).Assembly.Location;

    private string _directory = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"UniCortexReferenceCacheTest-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public void Get_ReturnsOneReferencePerExistingFile()
    {
        // Arrange
        var cache = new CSharpScriptReferenceCache();
        var first = CopyAssembly(s_assemblyFile, "First.dll");
        var second = CopyAssembly(s_otherAssemblyFile, "Second.dll");
        var missing = Path.Combine(_directory, "Missing.dll");

        // Act
        var references = cache.Get([first, missing, second, first]);

        // Assert
        Assert.That(references.Select(reference => reference.Display), Is.EqualTo(new[] { first, second }));
    }

    [Test]
    public void Get_ReturnsSameReference_WhileFileIsUnchanged()
    {
        // Arrange
        var cache = new CSharpScriptReferenceCache();
        var path = CopyAssembly(s_assemblyFile, "Kept.dll");
        var reference = cache.Get([path]).Single();

        // Act
        var referenceAgain = cache.Get([path]).Single();

        // Assert
        Assert.That(referenceAgain, Is.SameAs(reference));
    }

    [Test]
    public void Get_ReadsFileAgain_WhenItChanged()
    {
        // Arrange
        var cache = new CSharpScriptReferenceCache();
        var path = CopyAssembly(s_assemblyFile, "Recompiled.dll");
        var reference = cache.Get([path]).Single();
        File.Copy(s_otherAssemblyFile, path, overwrite: true);

        // Act
        var referenceAfterChange = cache.Get([path]).Single();

        // Assert
        Assert.That(referenceAfterChange, Is.Not.SameAs(reference));
        Assert.That(GetAssemblyName(referenceAfterChange), Is.EqualTo(typeof(Enumerable).Assembly.GetName().Name));
    }

    [Test]
    public void Get_DropsReferences_ThatAreNoLongerAskedFor()
    {
        // Arrange
        var cache = new CSharpScriptReferenceCache();
        var path = CopyAssembly(s_assemblyFile, "Dropped.dll");
        var other = CopyAssembly(s_otherAssemblyFile, "Other.dll");
        var reference = cache.Get([path]).Single();
        cache.Get([other]);

        // Act
        var referenceAfterDrop = cache.Get([path]).Single();

        // Assert
        Assert.That(referenceAfterDrop, Is.Not.SameAs(reference));
    }

    [Test]
    public void Get_DoesNotThrow_ForFileThatIsNotAnAssembly()
    {
        // Arrange
        var cache = new CSharpScriptReferenceCache();
        var path = Path.Combine(_directory, "NotAnAssembly.dll");
        File.WriteAllText(path, "not an assembly");

        // Act
        var references = cache.Get([path]);

        // Assert
        // The compilation that uses the reference reports the file as an error.
        Assert.That(references, Has.Count.EqualTo(1));
    }

    private string CopyAssembly(string source, string fileName)
    {
        var path = Path.Combine(_directory, fileName);
        File.Copy(source, path);
        return path;
    }

    private static string GetAssemblyName(MetadataReference reference)
    {
        var metadata = (AssemblyMetadata)((PortableExecutableReference)reference).GetMetadata();
        return metadata.GetModules()[0].Name.Replace(".dll", "");
    }
}
