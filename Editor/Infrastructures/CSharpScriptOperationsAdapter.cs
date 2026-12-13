using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class CSharpScriptOperationsAdapter : ICSharpScriptOperations
    {
        /// <inheritdoc />
        public List<string> GetReferencePaths()
        {
            var names = new HashSet<string>();
            var paths = new List<string>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                // Assemblies loaded from bytes (e.g. by earlier /csharp/execute requests) have no file.
                if (assembly.IsDynamic || string.IsNullOrEmpty(assembly.Location) || !File.Exists(assembly.Location))
                {
                    continue;
                }

                // A compiler rejects two references with the same assembly name, so keep the first one loaded.
                if (names.Add(assembly.GetName().Name))
                {
                    paths.Add(assembly.Location);
                }
            }

            return paths;
        }

        /// <inheritdoc />
        public ExecuteCSharpResponse Execute(byte[] assembly)
        {
            Assembly loaded;
            try
            {
                // The assembly stays loaded until the next domain reload: Mono cannot unload it.
                // Mono reads no debug symbols for an assembly loaded from bytes, so stack traces have no line numbers.
                loaded = Assembly.Load(assembly);
            }
            catch (BadImageFormatException exception)
            {
                throw new ArgumentException($"assembly is not a valid .NET assembly: {exception.Message}");
            }

            return CSharpScriptRunner.Run(FindEntryPoint(loaded));
        }

        /// <summary>
        /// Finds the method named in CSharpScriptEntryPoint, which runs the code and returns the string it returns.
        /// </summary>
        internal static Func<string> FindEntryPoint(Assembly assembly)
        {
            var method = assembly.GetType(CSharpScriptEntryPoint.TypeName)?.GetMethod(
                CSharpScriptEntryPoint.MethodName, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes,
                null);
            if (method == null || method.ReturnType != typeof(string))
            {
                throw new ArgumentException(
                    $"assembly has no method 'public static string {CSharpScriptEntryPoint.TypeName}." +
                    $"{CSharpScriptEntryPoint.MethodName}()'.");
            }

            return (Func<string>)Delegate.CreateDelegate(typeof(Func<string>), method);
        }
    }
}
