namespace ISpy.Utilities;

internal static class DecompilerFactory {
    private static readonly ConditionalWeakTable<CSharpDecompiler, TrackedAssemblyResolver> Resolvers = new();

    internal static bool TryGetResolver(CSharpDecompiler decompiler, out TrackedAssemblyResolver? resolver)
        => Resolvers.TryGetValue(decompiler, out resolver);

    internal static void Release(CSharpDecompiler decompiler) {
        if (Resolvers.TryGetValue(decompiler, out TrackedAssemblyResolver? resolver)) {
            resolver.Dispose();
            Resolvers.Remove(decompiler);
        }
        decompiler.TypeSystem.MainModule.MetadataFile?.Dispose();
    }

    internal static IDisposable Lifetime(CSharpDecompiler decompiler) => new OwnedLifetime(decompiler);
    private sealed class OwnedLifetime : IDisposable {
        private readonly CSharpDecompiler _decompiler;
        public OwnedLifetime(CSharpDecompiler decompiler) => _decompiler = decompiler;
        public void Dispose() => Release(_decompiler);
    }
    public static CSharpDecompiler Create(string assemblyPath, DecompilerSettings settings) {
        ArgumentGuards.ThrowIfNullOrWhiteSpace(assemblyPath, nameof(assemblyPath));
        ArgumentGuards.ThrowIfNull(settings, nameof(settings));

        // Match ILSpy's path constructor while reusing the same PE image for framework detection.
        settings = settings.Clone();
        settings.LoadInMemory = true;
        var module = new PEFile(assemblyPath, new FileStream(assemblyPath, FileMode.Open, FileAccess.Read),
            PEStreamOptions.PrefetchEntireImage,
            settings.ApplyWindowsRuntimeProjections ? MetadataReaderOptions.Default : MetadataReaderOptions.None);
        TrackedAssemblyResolver? tracked = null;
        try {
            string targetFrameworkId = DetectTargetFrameworkId(module);
            var resolver = new UniversalAssemblyResolver(
                assemblyPath,
                settings.ThrowOnAssemblyResolveErrors,
                targetFrameworkId,
                runtimePack: null,
                PEStreamOptions.PrefetchEntireImage,
                MetadataReaderOptions.Default
            );

            tracked = new TrackedAssemblyResolver(resolver, module);
            var decompiler = new CSharpDecompiler(module, tracked, settings);
            Resolvers.Add(decompiler, tracked);
            return decompiler;
        }
        catch {
            tracked?.Dispose();
            module.Dispose();
            throw;
        }
    }

    private static string DetectTargetFrameworkId(PEFile module) {
        try {
            return module.Metadata.DetectTargetFrameworkId();
        }
        catch {
            return string.Empty;
        }
    }
}
