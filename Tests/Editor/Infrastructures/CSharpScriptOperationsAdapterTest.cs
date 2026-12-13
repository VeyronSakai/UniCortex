using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class CSharpScriptOperationsAdapterTest
    {
        [Test]
        public void GetReferencePaths_ReturnsExistingFilesOfLoadedAssemblies_OncePerName()
        {
            // Arrange
            var adapter = new CSharpScriptOperationsAdapter();

            // Act
            var paths = adapter.GetReferencePaths();

            // Assert
            Assert.That(paths.Select(Path.GetFileName), Has.Member("UnityEngine.CoreModule.dll"));
            Assert.That(paths.Select(Path.GetFileName), Has.Member("UnityEditor.CoreModule.dll").Or
                .Member("UnityEditor.dll"));
            Assert.That(paths.All(File.Exists), Is.True);
            CollectionAssert.AllItemsAreUnique(paths.Select(Path.GetFileNameWithoutExtension));
        }

        [Test]
        public void Execute_ThrowsArgumentException_WhenBytesAreNotAnAssembly()
        {
            // Arrange
            var adapter = new CSharpScriptOperationsAdapter();

            // Act & Assert
            var exception = Assert.Throws<ArgumentException>(() => adapter.Execute(new byte[] { 1, 2, 3 }));
            StringAssert.Contains("not a valid .NET assembly", exception.Message);
        }

        [Test]
        public void FindEntryPoint_ThrowsArgumentException_WhenAssemblyHasNoEntryPoint()
        {
            // Act & Assert
            var exception = Assert.Throws<ArgumentException>(() =>
                CSharpScriptOperationsAdapter.FindEntryPoint(typeof(CSharpScriptOperationsAdapterTest).Assembly));
            StringAssert.Contains("public static string UniCortexScript.Run()", exception.Message);
        }
    }
}
