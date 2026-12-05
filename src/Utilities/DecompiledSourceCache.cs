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
    private sealed record Entry((string Path, string Identity) Key, string Source, MetadataFileStamp[] Files, SourceMetadata? Metadata);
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
            if (!DecompilerFactory.TryGetResolver(decompiler, out TrackedAssemblyResolver? resolver)
                || resolver is null || !resolver.IsCurrent)
                return;
            MetadataFileStamp[] files = resolver.Stamps;

            var key = (path, identity);
            var entry = new Entry(key, source, files, metadataInfo);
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

}
