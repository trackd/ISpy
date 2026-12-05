namespace ISpy.Utilities;

/// <summary>Bounded cache of immutable default source; never retains live decompilers or metadata readers.</summary>
internal static class DecompiledSourceCache {
    private const int MaxEntries = 64;
    private const int MaxCharacters = 2_000_000;
    private static readonly object Sync = new();
    private static readonly Dictionary<(string Path, string Identity), LinkedListNode<Entry>> Entries = new();
    private static readonly LinkedList<Entry> Order = new();
    private static int _characters;

    internal sealed record SourceMetadata(string? TypeName, IReadOnlyList<string> MethodNames, IReadOnlyList<int> Tokens);
    private sealed record Entry((string Path, string Identity) Key, string Source, FileStamp[] Files, SourceMetadata? Metadata);
    private readonly record struct FileStamp(string Path, long Length, DateTime WriteTime, long MvidOffset = 0, Guid Mvid = default) {
        public static FileStamp Read(string path) {
            var file = new FileInfo(path);
            return new FileStamp(path, file.Length, file.LastWriteTimeUtc);
        }
        public bool IsCurrent() {
            FileStamp current = Read(Path);
            if (Length != current.Length || WriteTime != current.WriteTime)
                return false;
            if (Mvid == Guid.Empty)
                return true;
            using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            stream.Position = MvidOffset;
#if NETSTANDARD2_0
            var bytes = new byte[16];
            int position = 0;
            while (position < bytes.Length) {
                int read = stream.Read(bytes, position, bytes.Length - position);
                if (read == 0) return false;
                position += read;
            }
            return new Guid(bytes) == Mvid;
#else
            Span<byte> bytes = stackalloc byte[16];
            stream.ReadExactly(bytes);
            return new Guid(bytes) == Mvid;
#endif
        }
    }

    public static bool TryGet(string path, string identity, out string? source) {
        return TryGet(path, identity, out source, out _);
    }

    public static bool TryGet(string path, string identity, out string? source, out SourceMetadata? metadata) {
        metadata = null;
        var key = (path, identity);
        LinkedListNode<Entry>? node;
        lock (Sync) {
            if (!Entries.TryGetValue(key, out node)) {
                source = null;
                return false;
            }
        }
        try {
            if (node.Value.Files.All(file => file.IsCurrent())) {
                lock (Sync) {
                    if (node.List is not null) {
                        Order.Remove(node);
                        Order.AddLast(node);
                    }
                }
                source = node.Value.Source;
                metadata = node.Value.Metadata;
                return true;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }

        lock (Sync) {
            if (node.List is not null)
                Remove(node);
        }
        source = null;
        return false;
    }

    public static void Store(string path, string identity, string source, CSharpDecompiler decompiler, SourceMetadata? metadataInfo = null) {
        if (source.Length == 0 || source.Length > MaxCharacters || decompiler.Errors.Count != 0)
            return;
        try {
            var files = new List<FileStamp>();
            if (!DecompilerFactory.TryGetResolver(decompiler, out TrackedAssemblyResolver? resolver)
                || resolver is null || !resolver.IsComplete)
                return;
            var visited = new HashSet<string>(StringComparer.Ordinal);
            if (!AddFile(decompiler.TypeSystem.MainModule.MetadataFile, visited, files))
                return;
            foreach (MetadataFile metadata in resolver.Files)
                if (!AddFile(metadata, visited, files))
                    return;
            if (files.Count == 0)
                return;

            var key = (path, identity);
            var entry = new Entry(key, source, files.ToArray(), metadataInfo);
            lock (Sync) {
                if (Entries.TryGetValue(key, out LinkedListNode<Entry>? previous))
                    Remove(previous);
                while (Order.First is not null && (Entries.Count >= MaxEntries || _characters + source.Length > MaxCharacters))
                    Remove(Order.First);
                Entries.Add(key, Order.AddLast(entry));
                _characters += source.Length;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or BadImageFormatException or InvalidOperationException or NotSupportedException) {
            // Caching is optional; failed validation must not turn successful decompilation into an error.
        }
    }

    private static void Remove(LinkedListNode<Entry> node) {
        Entries.Remove(node.Value.Key);
        _characters -= node.Value.Source.Length;
        Order.Remove(node);
    }

    private static bool AddFile(MetadataFile metadata, HashSet<string> visited, List<FileStamp> files) {
        // Validate every resolution, even duplicates, in case a dependency changed during decompilation.
        GuidHandle handle = metadata.Metadata.GetModuleDefinition().Mvid;
        if (handle.IsNil || !File.Exists(metadata.FileName))
            return false;
        Guid mvid = metadata.Metadata.GetGuid(handle);
        long offset = metadata.MetadataOffset + MetadataReaderExtensions.GetHeapMetadataOffset(metadata.Metadata, HeapIndex.Guid)
            + (MetadataTokens.GetHeapOffset(handle) - 1L) * 16;
        FileStamp stamp = FileStamp.Read(metadata.FileName) with { MvidOffset = offset, Mvid = mvid };
        if (mvid == Guid.Empty || !stamp.IsCurrent())
            return false;
        if (visited.Add(metadata.FileName))
            files.Add(stamp);
        return true;
    }
}
