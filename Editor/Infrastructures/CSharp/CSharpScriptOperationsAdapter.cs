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
        // Assemblies are only added to a domain, never removed, and each /csharp/execute request adds one. Reading
        // the name and the location of every assembly again for each request allocated hundreds of KB, so the
        // assemblies examined so far are kept with what was found, and a request examines only the new ones.
        private readonly object _gate = new object();
        private readonly HashSet<Assembly> _examined = new HashSet<Assembly>();
        private readonly HashSet<string> _names = new HashSet<string>();
        private readonly List<string> _paths = new List<string>();

        /// <inheritdoc />
        public List<string> GetReferencePaths()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();

            // Requests come on the HTTP server's threads.
            lock (_gate)
            {
                for (var i = 0; i < assemblies.Length; i++)
                {
                    var assembly = assemblies[i];
                    if (!_examined.Add(assembly))
                    {
                        continue;
                    }

                    // Assemblies loaded from bytes (e.g. by earlier /csharp/execute requests) have no file.
                    if (assembly.IsDynamic)
                    {
                        continue;
                    }

                    var location = assembly.Location;
                    if (string.IsNullOrEmpty(location) || !File.Exists(location))
                    {
                        continue;
                    }

                    // A compiler rejects two references with the same assembly name, so keep the first one loaded.
                    if (_names.Add(assembly.GetName().Name))
                    {
                        _paths.Add(location);
                    }
                }

                // A copy, because the caller serializes the list while another request may add to this one.
                return new List<string>(_paths);
            }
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
