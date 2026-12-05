namespace ISpy.Utilities;

/// <summary>Records the actual dependency reads, including forwarding facades, without resolving unrelated files again.</summary>
internal sealed class TrackedAssemblyResolver : IAssemblyResolver, IAssemblyReferenceClassifier, IDisposable {
    private readonly UniversalAssemblyResolver _inner;
    private readonly ConcurrentBag<MetadataFile> _files = new();
    private int _unresolved;

    public TrackedAssemblyResolver(UniversalAssemblyResolver inner) => _inner = inner;
    public bool IsComplete => Volatile.Read(ref _unresolved) == 0;
    public MetadataFile[] Files => _files.ToArray();

    private MetadataFile? Track(MetadataFile? file) {
        if (file is null) Interlocked.Exchange(ref _unresolved, 1);
        else _files.Add(file);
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
        while (_files.TryTake(out MetadataFile? file))
            file.Dispose();
    }
}
