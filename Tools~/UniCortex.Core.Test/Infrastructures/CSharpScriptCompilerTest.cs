using System.Reflection;
using NUnit.Framework;
using UniCortex.Core.Infrastructures;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.Test.Infrastructures;

[TestFixture]
public class CSharpScriptCompilerTest
{
    // The assemblies of this test process stand in for those loaded in the Editor.
    private static readonly string[] s_referencePaths =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);

    private static readonly string[] s_implicitUsings = ["System", "System.Linq"];

    [Test]
    public void Compile_ReturnsAssemblyWhoseEntryPointReturnsString()
    {
        // Act
        var compilation = CSharpScriptCompiler.Compile(
            "var values = new[] { 1, 2 };\nreturn values.Sum().ToString();", s_referencePaths, s_implicitUsings);

        // Assert
        Assert.That(compilation.Errors, Is.Empty);
        Assert.That(Run(compilation.Assembly!), Is.EqualTo("3"));
    }

    [Test]
    public void Compile_ReturnsNull_WhenCodeHasNoReturn()
    {
        // Act
        var compilation = CSharpScriptCompiler.Compile("var value = 1;", s_referencePaths, s_implicitUsings);

        // Assert
        Assert.That(Run(compilation.Assembly!), Is.Null);
    }

    [Test]
    public void Compile_AcceptsUsingDirectivesBeforeStatements()
    {
        // Act
        var compilation = CSharpScriptCompiler.Compile(
            "using System.Text;\nusing Builder = System.Text.StringBuilder;\n" +
            "return new Builder(\"a\").Append(1).ToString();",
            s_referencePaths, s_implicitUsings);

        // Assert
        Assert.That(compilation.Errors, Is.Empty);
        Assert.That(Run(compilation.Assembly!), Is.EqualTo("a1"));
    }

    [Test]
    public void Compile_LetsCodeReplaceImplicitAlias()
    {
        // Arrange
        string[] implicitUsings = ["Builder = System.Text.StringBuilder"];

        // Act
        var compilation = CSharpScriptCompiler.Compile(
            "using Builder = System.Collections.Generic.List<int>;\nreturn new Builder { 1 }.Count.ToString();",
            s_referencePaths, implicitUsings);

        // Assert
        Assert.That(compilation.Errors, Is.Empty);
        Assert.That(Run(compilation.Assembly!), Is.EqualTo("1"));
    }

    [Test]
    public void Compile_ReportsError_WhenCodeReturnsValueThatIsNotString()
    {
        // Act
        var compilation = CSharpScriptCompiler.Compile("return 1;", s_referencePaths, s_implicitUsings);

        // Assert
        Assert.That(compilation.Errors, Has.Some.StartsWith("(1,8): error CS0029:"));
    }

    [Test]
    public void Compile_ReportsErrorsAtLinesAndColumnsOfCode()
    {
        // Act
        var compilation = CSharpScriptCompiler.Compile("var value = 1;\n  Missing();", s_referencePaths,
            s_implicitUsings);

        // Assert
        Assert.That(compilation.Assembly, Is.Null);
        Assert.That(compilation.Errors, Has.Some.StartsWith("(2,3): error CS0103:"));
    }

    [Test]
    public void Compile_ReportsErrorsAtLinesOfCode_AfterUsingDirectives()
    {
        // Act
        var compilation = CSharpScriptCompiler.Compile("using System.Text;\n\nMissing();", s_referencePaths,
            s_implicitUsings);

        // Assert
        Assert.That(compilation.Errors, Has.Some.StartsWith("(3,1): error CS0103:"));
    }

    [Test]
    public void Compile_ReportsUnknownNamespaceAtItsUsingDirective()
    {
        // Act
        var compilation = CSharpScriptCompiler.Compile("using No.Such.Namespace;\nreturn \"\";", s_referencePaths,
            s_implicitUsings);

        // Assert
        Assert.That(compilation.Errors, Has.Some.StartsWith("(1,7): error CS0246:"));
    }

    private static string? Run(byte[] assembly)
    {
        var type = Assembly.Load(assembly).GetType(CSharpScriptEntryPoint.TypeName)!;
        return (string?)type.GetMethod(CSharpScriptEntryPoint.MethodName)!.Invoke(null, null);
    }
}
