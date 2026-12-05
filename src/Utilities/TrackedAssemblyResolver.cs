namespace ISpy.Utilities;

/// <summary>Records the actual dependency reads, including forwarding facades, without resolving unrelated files again.</summary>
internal sealed class TrackedAssemblyResolver : IAssemblyResolver, IAssemblyReferenceClassifier, IDisposable {
    private readonly UniversalAssemblyResolver _inner;
    private readonly ConcurrentBag<MetadataFile> _files = new();
    private readonly ConcurrentDictionary<MetadataFile, MetadataFileStamp> _stamps = new();
    private int _unresolved;

    public TrackedAssemblyResolver(UniversalAssemblyResolver inner, MetadataFile mainModule) {
        _inner = inner;
        Capture(mainModule);
    }
    public bool IsComplete => Volatile.Read(ref _unresolved) == 0;
    public MetadataFileStamp[] Stamps => [.. _stamps.Values];
    public bool IsCurrent {
        get {
            if (!IsComplete) return false;
            try {
                foreach (var entry in _stamps) if (!entry.Value.IsCurrent()) return false;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return false; }
        }
    }

    private void Capture(MetadataFile file) {
        if (_stamps.ContainsKey(file)) return;
        try { _stamps.TryAdd(file, MetadataFileStamp.Capture(file)); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or InvalidOperationException or NotSupportedException or BadImageFormatException) {
            Interlocked.Exchange(ref _unresolved, 1);
        }
    }

    private MetadataFile? Track(MetadataFile? file) {
        if (file is null) Interlocked.Exchange(ref _unresolved, 1);
        else { _files.Add(file); Capture(file); }
        return file;
    }

    public MetadataFile? Resolve(IAssemblyReference reference) => Track(_inner.Resolve(reference));
    public IDisposable? BeginSnapshot() => _inner.BeginSnapshot();
    public MetadataFile? ResolveModule(MetadataFile mainModule, string moduleName) => Track(_inner.ResolveModule(mainModule, moduleName));
    public async Task<MetadataFile?> ResolveAsync(IAssemblyReference reference)
        => Track(await _inner.ResolveAsync(reference).ConfigureAwait(false));
    public async Task<MetadataFile?> ResolveModuleAsync(MetadataFile mainModule, string moduleName)
        => Track(await _inner.ResolveModuleAsync(mainModule, moduleName).ConfigureAwait(false));
    public bool IsGacAssembly(IAssemblyReference reference) => _inner.IsGacAssembly(reference);
    public bool IsSharedAssembly(IAssemblyReference reference, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? runtimePack)
        => _inner.IsSharedAssembly(reference, out runtimePack);

    public void Dispose() {
        _stamps.Clear();
        while (_files.TryTake(out MetadataFile? file))
            file.Dispose();
    }
}
