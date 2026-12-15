using System.Reflection.PortableExecutable;
using Microsoft.CodeAnalysis;

namespace UniCortex.Core.Infrastructures;

/// <summary>
/// Keeps the references to the assembly files that code is compiled against, from one compilation to the next.
/// The Editor has about 160 assemblies loaded (60 MB of files). Reading them for every compilation took most of its
/// time (about 80 ms of it, against 3 ms with the references kept), and each compilation left their contents in
/// native memory until a finalizer ran, so the memory of the MCP server grew with every execute_csharp. Only the
/// metadata of a file is read, which is all that a reference needs.
/// </summary>
internal sealed class CSharpScriptReferenceCache
{
    private readonly Lock _gate = new();
    private Dictionary<string, Entry> _entries = new();

    /// <summary>
    /// Returns a reference for each file that exists, reading only the files that are new or have changed since
    /// they were read (a recompiled script assembly keeps its path). References to files that are no longer asked
    /// for are dropped, so that the cache holds no more than the last set of files.
    /// </summary>
    public List<MetadataReference> Get(IReadOnlyList<string> paths)
    {
        lock (_gate)
        {
            var entries = new Dictionary<string, Entry>(paths.Count);
            var references = new List<MetadataReference>(paths.Count);

            // By index: foreach over the interface would allocate an enumerator.
            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                var file = new FileInfo(path);
                if (!file.Exists || entries.ContainsKey(path))
                {
                    continue;
                }

                var stamp = new FileStamp(file.LastWriteTimeUtc, file.Length);
                if (!_entries.TryGetValue(path, out var entry) || entry.Stamp != stamp)
                {
                    entry = new Entry(stamp, CreateReference(path));
                }

                entries.Add(path, entry);
                references.Add(entry.Reference);
            }

            _entries = entries;
            return references;
        }
    }

    /// <summary>
    /// Reads the metadata of the file and closes it, so that the Editor can replace the file at any time. A file
    /// whose metadata cannot be read gets a reference that is read when it is used, so that the compilation reports
    /// it as an error instead of this method throwing.
    /// </summary>
    private static MetadataReference CreateReference(string path)
    {
        try
        {
            // Shared like the config file: on Windows, the Editor could not replace an assembly that is open
            // without FileShare.Delete.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            return AssemblyMetadata.CreateFromStream(stream, PEStreamOptions.PrefetchMetadata)
                .GetReference(filePath: path);
        }
        catch (Exception exception) when (exception is BadImageFormatException or IOException)
        {
            return MetadataReference.CreateFromFile(path);
        }
    }

    private readonly record struct FileStamp(DateTime LastWriteTimeUtc, long Length);

    private sealed record Entry(FileStamp Stamp, MetadataReference Reference);
}
