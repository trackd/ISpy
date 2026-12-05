namespace ISpy.Cmdlets;

/// <summary>
/// Resolves methods or cmdlets and streams ILSpy decompiled source code for the matching members.
/// </summary>
[Cmdlet(VerbsData.Expand, "Type", DefaultParameterSetName = "InputObject")]
[OutputType(
    typeof(string),
    typeof(ISpyDecompilationResult)
)]
[Alias("ent")]
public class ExpandTypeCmdlet : PSCmdlet, IDisposable {
    private readonly Dictionary<string, CSharpDecompiler> _decompilerCache = new(AssemblyInput.PathComparer);

    [Parameter(
        ValueFromPipeline = true,
        Position = 0,
        ParameterSetName = "InputObject"
    )]
    public PSObject? InputObject { get; set; }

    [Parameter(
        ValueFromPipeline = true,
        ValueFromPipelineByPropertyName = true,
        ParameterSetName = "TypeInfo"
    )]
    public ISpyTypeInfo? InputType { get; set; }

    [Parameter(
        ValueFromPipeline = true,
        ValueFromPipelineByPropertyName = true,
        ParameterSetName = "DecompilationResult"
    )]
    public ISpyDecompilationResult? DecompilationInput { get; set; }

    [Parameter(
        ParameterSetName = "Explicit",
        ValueFromPipelineByPropertyName = true
    )]
    [Alias("AssemblyPath", "PSPath", "FilePath")]
    public string? Path { get; set; }

    [Parameter(
        Mandatory = true,
        ParameterSetName = "Explicit",
        ValueFromPipelineByPropertyName = true
    )]
    [ArgumentCompleter(typeof(LoadedTypeNameCompleter))]
    public string? TypeName { get; set; }

    [Parameter(
        HelpMessage = "Name of the method to decompile",
        ValueFromPipelineByPropertyName = true
    )]
    [ArgumentCompleter(typeof(LoadedMethodNameCompleter))]
    public string? MethodName { get; set; }

    [Parameter(
        HelpMessage = "When set, emit metadata objects instead of source"
    )]
    public SwitchParameter Metadata { get; set; }

    [Parameter(
        HelpMessage = "When set, include XML documentation comments in decompiled output if present"
    )]
    public SwitchParameter IncludeXml { get; set; }

    [Parameter(HelpMessage = "Bypass the bounded default-source cache and decompile fresh source.")]
    public SwitchParameter NoCache { get; set; }

    [Parameter(
        HelpMessage = "Custom decompiler settings to use when creating decompiler instances for decompilation"
    )]
    public DecompilerSettings? Settings { get; set; }

    [Parameter(
        HelpMessage = "Custom CSharpDecompiler instance to use instead of creating one from assembly path and defaults"
    )]
    public CSharpDecompiler? Decompiler { get; set; }

    private bool ShouldPostProcessOutput => Decompiler is null && Settings is null;
    private bool UseSourceCache => ShouldPostProcessOutput && !IncludeXml.IsPresent && !NoCache.IsPresent;

    protected override void ProcessRecord() {
        bool wroteResult = false;

        try {
            switch (ParameterSetName) {
                case "Explicit":
                    wroteResult = HandleExplicitParameters();
                    if (!wroteResult)
                        WriteVerbose("Explicit parameters did not produce output.");
                    return;

                case "TypeInfo":
                    if (InputType is null) {
                        WriteError(new ErrorRecord(new ArgumentNullException(nameof(InputType)), "MissingInputType", ErrorCategory.InvalidArgument, this));
                        return;
                    }

                    if (string.IsNullOrEmpty(MethodName)) {
                        if (TryDecompileTypeByAssembly(InputType.AssemblyPath ?? string.Empty, InputType.TypeName ?? InputType.FullName))
                            return;
                        return;
                    } {
                        string explicitAssemblyPath = GetResolvedAssemblyPath(InputType.AssemblyPath ?? string.Empty);
                        Assembly? explicitAssembly = LoadAssembly(explicitAssemblyPath);
                        if (explicitAssembly is null)
                            return;

                        Type? explicitType = explicitAssembly.GetType(InputType.TypeName ?? InputType.FullName, false, false);
                        if (explicitType is null) {
                            WriteError(new ErrorRecord(new ArgumentException($"Type '{InputType.TypeName ?? InputType.FullName}' not found in assembly '{explicitAssemblyPath}'"), "TypeNotFound", ErrorCategory.ObjectNotFound, InputType.TypeName));
                            return;
                        }

                        IEnumerable<ResolvedMethodTarget> resolved = TypeResolutionHelper.Resolve(explicitType, MethodName);
                        WriteResolvedMethods(resolved);
                        return;
                    }

                case "DecompilationResult":
                    if (DecompilationInput is null) {
                        WriteError(new ErrorRecord(new ArgumentNullException(nameof(DecompilationInput)), "MissingDecompilationInput", ErrorCategory.InvalidArgument, this));
                        return;
                    }

                    if (Metadata.IsPresent) {
                        WriteObject(DecompilationInput);
                        return;
                    }

                    if (DecompilationInput.Source is { Length: > 0 } decompilationSource) {
                        WriteFormattedSource(decompilationSource, DecompilationInput.TypeName, DecompilationInput.AssemblyPath, method: null);
                        return;
                    }

                    return;

                case "InputObject":
                default:
                    // Fall through to pipeline-style resolution using InputObject
                    break;
            }

            // InputObject parameter set: resolve input and attempt to decompile
            PSObject? inputPsObject = InputObject;

            if (inputPsObject?.BaseObject is ISpyAssemblyChange change) {
                WriteComparisonSource(change);
                return;
            }

            // If callers pipe ISpyTypeInfo or ISpyDecompilationResult by-value into InputObject
            // treat them as their respective parameter sets.
            if (inputPsObject?.BaseObject is ISpyTypeInfo pipedTypeInfo) {
                if (string.IsNullOrEmpty(MethodName)) {
                    if (TryDecompileTypeByAssembly(pipedTypeInfo.AssemblyPath ?? string.Empty, pipedTypeInfo.TypeName ?? pipedTypeInfo.FullName))
                        return;
                    return;
                }

                string pipedAssemblyPath = GetResolvedAssemblyPath(pipedTypeInfo.AssemblyPath ?? string.Empty);
                Assembly? pipedAssembly = LoadAssembly(pipedAssemblyPath);
                if (pipedAssembly is null)
                    return;

                Type? pipedType = pipedAssembly.GetType(pipedTypeInfo.TypeName ?? pipedTypeInfo.FullName, false, false);
                if (pipedType is null) {
                    WriteError(new ErrorRecord(new ArgumentException($"Type '{pipedTypeInfo.TypeName ?? pipedTypeInfo.FullName}' not found in assembly '{pipedAssemblyPath}'"), "TypeNotFound", ErrorCategory.ObjectNotFound, pipedTypeInfo.TypeName));
                    return;
                }

                IEnumerable<ResolvedMethodTarget> resolved = TypeResolutionHelper.Resolve(pipedType, MethodName);
                WriteResolvedMethods(resolved);
                return;
            }

            if (inputPsObject?.BaseObject is ISpyDecompilationResult pipedResult) {
                if (Metadata.IsPresent) {
                    WriteObject(pipedResult);
                    return;
                }

                if (pipedResult.Source is { Length: > 0 } pipedSource) {
                    WriteFormattedSource(pipedSource, pipedResult.TypeName, pipedResult.AssemblyPath, method: null);
                    return;
                }

                return;
            }

            string? inputFullName = inputPsObject?.BaseObject?.GetType()?.FullName;
            int tick = inputFullName?.IndexOf('`') ?? -1;
            string inputShortName = tick >= 0 ? inputFullName![..tick] : inputFullName ?? string.Empty;
            WriteVerbose($"Expand-Type ParameterSetName: {ParameterSetName}, input: {inputShortName}");
            object? resolvedInput = inputPsObject;
            if (PowerShellCommandResolver.TryGetCommandInfo(this, inputPsObject, out CommandInfo? resolvedCommand) && resolvedCommand is not null)
                resolvedInput = resolvedCommand;

            if (string.IsNullOrEmpty(MethodName) && TryResolveTypeInput(resolvedInput!, out Type? resolvedType) && resolvedType is not null) {
                string assemblyPath = ResolveAssemblyPath(resolvedType);
                string? source = GetTypeSource(assemblyPath, GetFullTypeName(resolvedType));
                if (source is null)
                    return;
                WriteDecompiledOutput(null, assemblyPath, source, resolvedType.FullName);
                WriteVerbose($"Expand-Type resolved type: {resolvedType.FullName}");
                wroteResult = true;
            }

            if (!wroteResult && PowerShellCommandResolver.TryGetScriptText(this, resolvedInput, out string? scriptText, out string? commandName)) {
                WriteObject(SourceOutputFactory.Create(scriptText!, commandName ?? "script", ".ps1"));
                return;
            }

            if (!wroteResult && string.IsNullOrEmpty(MethodName)) {
                IEnumerable<ResolvedMethodTarget> resolved = TypeResolutionHelper.Resolve(resolvedInput, MethodName);
                WriteResolvedMethods(resolved);
            }
            else if (!wroteResult) {
                foreach (ResolvedMethodTarget r in TypeResolutionHelper.Resolve(resolvedInput, MethodName)) {
                    WriteVerbose($"Expand-Type resolved method: {r.Method.DeclaringType?.FullName}.{r.Method.Name} (Token={r.Method.MetadataToken})");
                    WriteResolvedMethod(r);
                    wroteResult = true;
                }
            }

            if (!wroteResult) {
                WriteVerbose("Expand-Type did not locate a method to decompile.");
            }
        }
        catch (PipelineStoppedException) {
            throw;
        }
        catch (Exception ex) {
            WriteError(new ErrorRecord(
                ex,
                "ShowTypeDecompilationFailed",
                ErrorCategory.InvalidOperation,
                InputObject ?? (Path as object) ?? this));
        }
    }

    private bool HandleExplicitParameters() {
        if (TypeName is not { Length: > 0 } explicitTypeName)
            return false;

        if (Path is not { Length: > 0 } explicitPath) {
            if (!LoadedTypeResolver.TryResolveLoadedType(explicitTypeName, out Type? loadedType) || loadedType is null) {
                WriteError(new ErrorRecord(
                    new ArgumentException($"Loaded type not found: {TypeName}"),
                    "LoadedTypeNotFound",
                    ErrorCategory.ObjectNotFound,
                    TypeName));
                return false;
            }

            if (string.IsNullOrEmpty(MethodName)) {
                string assemblyPath = ResolveAssemblyPath(loadedType);
                string fullTypeName = GetFullTypeName(loadedType);
                string? source = GetTypeSource(assemblyPath, fullTypeName);
                if (source is null)
                    return false;

                WriteDecompiledOutput(null, assemblyPath, source, fullTypeName);
                return true;
            }

            IEnumerable<ResolvedMethodTarget> resolvedLoaded = TypeResolutionHelper.Resolve(loadedType, MethodName);
            WriteResolvedMethods(resolvedLoaded);
            return true;
        }

        string resolvedAssembly = GetResolvedAssemblyPath(explicitPath);
        if (!File.Exists(resolvedAssembly)) {
            WriteError(new ErrorRecord(
                new FileNotFoundException($"Assembly not found: {resolvedAssembly}"),
                "AssemblyNotFound",
                ErrorCategory.InvalidArgument,
                resolvedAssembly));
            return false;
        }

        if (string.IsNullOrEmpty(MethodName)) {
            string? source = GetTypeSource(resolvedAssembly, TypeName);
            if (source is null)
                return false;
            WriteDecompiledOutput(null, resolvedAssembly, source, TypeName);
            return true;
        }

        bool wrote = false;
        foreach (ResolvedMethodTarget resolved in ResolveExplicitTargets(resolvedAssembly)) {
            WriteResolvedMethod(resolved);
            wrote = true;
        }

        if (!wrote) {
            WriteError(new ErrorRecord(
                new ArgumentException($"No method named '{MethodName}' was found on type '{TypeName}'."),
                "MethodNotFound",
                ErrorCategory.ObjectNotFound,
                MethodName));
        }

        return wrote;
    }

    private IEnumerable<ResolvedMethodTarget> ResolveExplicitTargets(string assemblyPath) {
        Assembly? assembly = LoadAssembly(assemblyPath);
        if (assembly is null)
            yield break;

        Type? type = assembly.GetType(TypeName!, false, false);
        if (type is null) {
            WriteError(new ErrorRecord(
                new ArgumentException($"Type '{TypeName}' was not found in assembly '{assemblyPath}'."),
                "TypeNotFound",
                ErrorCategory.ObjectNotFound,
                TypeName));
            yield break;
        }

        foreach (ResolvedMethodTarget resolved in TypeResolutionHelper.Resolve(type, MethodName))
            yield return resolved;
    }

    private void WriteResolvedMethod(ResolvedMethodTarget resolved) {
        string? source = GetSource(resolved.AssemblyPath, "M:" + resolved.Method.MetadataToken.ToString(CultureInfo.InvariantCulture),
            decompiler => ILSpyDecompiler.DecompileMethod(resolved.Method, showXmlDocumentation: IncludeXml.IsPresent, decompiler: decompiler));
        if (source is null)
            return;

        var result = new ISpyDecompilationResult {
            AssemblyPath = resolved.AssemblyPath,
            TypeName = resolved.Method.DeclaringType?.FullName,
            Source = source,
            Success = !string.IsNullOrEmpty(source),
            MethodNames = [resolved.Method.Name],
            MetadataTokens = [resolved.Method.MetadataToken]
        };

        if (Metadata.IsPresent) {
            WriteObject(result);
            return;
        }

        if (source is { Length: > 0 }) {
            WriteFormattedSource(source, resolved.Method.DeclaringType?.FullName, resolved.AssemblyPath, resolved.Method);
        }
    }

    private void WriteDecompiledOutput(MethodBase? method, string assemblyPath, string? source, string? declaringTypeHint) {
        var result = new ISpyDecompilationResult {
            AssemblyPath = assemblyPath,
            TypeName = declaringTypeHint,
            Source = source,
            Success = !string.IsNullOrEmpty(source),
            MethodNames = method is null ? null : [method.Name],
            MetadataTokens = method is null ? null : [method.MetadataToken]
        };

        if (Metadata.IsPresent) {
            WriteObject(result);
            return;
        }

        if (result.Source is { Length: > 0 } resultSource) {
            WriteFormattedSource(resultSource, declaringTypeHint, assemblyPath, method);
        }
    }

    private string GetResolvedAssemblyPath(string candidate) {
        string resolved = GetUnresolvedProviderPathFromPSPath(candidate);
        return string.IsNullOrEmpty(resolved) ? candidate : resolved;
    }

    private bool TryDecompileTypeByAssembly(string assemblyPathCandidate, string typeFullName) {
        if (string.IsNullOrWhiteSpace(assemblyPathCandidate)) {
            if (!LoadedTypeResolver.TryResolveLoadedType(typeFullName, out Type? loadedType) || loadedType is null) {
                WriteError(new ErrorRecord(new FileNotFoundException($"Assembly path was not provided and loaded type '{typeFullName}' could not be resolved."), "AssemblyNotFound", ErrorCategory.InvalidArgument, typeFullName));
                return false;
            }

            string assemblyPath = ResolveAssemblyPath(loadedType);
            string resolvedTypeName = GetFullTypeName(loadedType);
            string? sourceByLoadedType = GetTypeSource(assemblyPath, resolvedTypeName);
            if (sourceByLoadedType is null)
                return false;

            WriteDecompiledOutput(null, assemblyPath, sourceByLoadedType, resolvedTypeName);
            return true;
        }

        string resolvedAssembly = GetResolvedAssemblyPath(assemblyPathCandidate);
        if (!File.Exists(resolvedAssembly)) {
            WriteError(new ErrorRecord(new FileNotFoundException($"Assembly not found: {resolvedAssembly}"), "AssemblyNotFound", ErrorCategory.InvalidArgument, resolvedAssembly));
            return false;
        }

        string? source = GetTypeSource(resolvedAssembly, typeFullName);
        if (source is null)
            return false;

        if (Metadata.IsPresent) {
            Assembly? asm = LoadAssembly(resolvedAssembly);
            if (asm is null) return false;

            Type? refl = asm.GetType(typeFullName, false, false);
            string[] methodNames = [];
            int[] metadataTokens = [];
            if (refl is not null) {
                MethodInfo[] methods = ReflectionCache.GetMethods(refl, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                methodNames = [.. methods.Where(m => !(m.Name?.Length > 0 && m.Name[0] == '<')).Select(m => m.Name)];
                metadataTokens = [.. methods.Where(m => !(m.Name?.Length > 0 && m.Name[0] == '<')).Select(m => m.MetadataToken)];
            }

            var result = new ISpyDecompilationResult {
                AssemblyPath = resolvedAssembly,
                TypeName = typeFullName,
                Source = source,
                Success = !string.IsNullOrEmpty(source),
                MethodNames = methodNames,
                MetadataTokens = metadataTokens
            };

            WriteObject(result);
            return true;
        }

        WriteDecompiledOutput(null, resolvedAssembly, source, typeFullName);
        return true;
    }

    private void WriteResolvedMethods(IEnumerable<ResolvedMethodTarget> resolvedTargets) {
        var methodsByAssembly = new Dictionary<string, List<MethodBase>>(AssemblyInput.PathComparer);
        var methodNamesByAssembly = new Dictionary<string, List<string>>(AssemblyInput.PathComparer);
        var tokensByAssembly = new Dictionary<string, HashSet<int>>(AssemblyInput.PathComparer);

        foreach (ResolvedMethodTarget resolved in resolvedTargets) {
            MethodBase method = resolved.Method;
            WriteVerbose($"Expand-Type resolved method: {method.DeclaringType?.FullName}.{method.Name} (Token={method.MetadataToken})");

            string assemblyPath = resolved.AssemblyPath;
            List<string>? assemblyMethodNames;
            HashSet<int>? assemblyMetadataTokens;
            if (!methodsByAssembly.TryGetValue(assemblyPath, out List<MethodBase>? methodList)) {
                methodList = [];
                methodsByAssembly[assemblyPath] = methodList;
                assemblyMethodNames = [];
                assemblyMetadataTokens = [];
                methodNamesByAssembly[assemblyPath] = assemblyMethodNames;
                tokensByAssembly[assemblyPath] = assemblyMetadataTokens;
            }
            else {
                assemblyMethodNames = methodNamesByAssembly[assemblyPath];
                assemblyMetadataTokens = tokensByAssembly[assemblyPath];
            }

            if (!assemblyMetadataTokens.Add(method.MetadataToken))
                continue;

            methodList.Add(method);
            assemblyMethodNames.Add(method.Name);
        }

        foreach (KeyValuePair<string, List<MethodBase>> entry in methodsByAssembly) {
            if (entry.Value.Count == 0)
                continue;

            MethodBase firstMethod = entry.Value[0];

            string identity = "M:" + string.Join(",", entry.Value.Select(method => method.MetadataToken.ToString(CultureInfo.InvariantCulture)));
            string? source = GetSource(entry.Key, identity, decompiler => ILSpyDecompiler.DecompileMethods(
                entry.Value, showXmlDocumentation: IncludeXml.IsPresent, useUsingDeclarations: true, decompiler: decompiler));
            if (source is null)
                continue;

            var result = new ISpyDecompilationResult {
                AssemblyPath = entry.Key,
                TypeName = firstMethod.DeclaringType?.FullName,
                Source = source,
                Success = !string.IsNullOrEmpty(source),
                MethodNames = [.. methodNamesByAssembly[entry.Key]],
                MetadataTokens = [.. tokensByAssembly[entry.Key]]
            };

            if (Metadata.IsPresent) {
                WriteObject(result);
            }
            else if (source is { Length: > 0 }) {
                WriteFormattedSource(source, firstMethod.DeclaringType?.FullName, entry.Key, firstMethod);
            }
        }
    }

    private void WriteComparisonSource(ISpyAssemblyChange change) {
        ISpySnapshot? snapshot = change.After ?? change.Before;
        if (snapshot is not ISpyDeclarationSnapshot) {
            WriteError(new ErrorRecord(new ArgumentException("Only type or member changes can be decompiled."),
                "ComparisonEntityNotDecompilable", ErrorCategory.InvalidArgument, change));
            return;
        }

        string assemblyPath = GetResolvedAssemblyPath(AssemblyInput.GetPath(change));
        string cacheIdentity = "D:" + snapshot.Identity + ":" + MethodName;
        if (UseSourceCache && DecompiledSourceCache.TryGet(assemblyPath, cacheIdentity, out string? cachedSource,
            out DecompiledSourceCache.SourceMetadata? cachedMetadata) && cachedSource is not null && cachedMetadata is not null) {
            WriteComparisonOutput(cachedSource, cachedMetadata.TypeName, assemblyPath,
                cachedMetadata.MethodNames, cachedMetadata.Tokens);
            return;
        }
        CSharpDecompiler? decompiler = GetDecompilerForAssembly(assemblyPath);
        if (decompiler is null)
            return;
        IEntity? entity = ICSharpCode.Decompiler.Documentation.IdStringProvider.FindEntity(snapshot.Identity,
            new SimpleTypeResolveContext(decompiler.TypeSystem.MainModule));
        if (entity is null) {
            WriteError(new ErrorRecord(new ArgumentException($"Declaration '{snapshot.Identity}' was not found."),
                "ComparisonEntityNotFound", ErrorCategory.ObjectNotFound, snapshot.Identity));
            return;
        }

        EntityHandle[] handles;
        string[] methodNames;
        if (!string.IsNullOrEmpty(MethodName) && entity is ITypeDefinition methodOwner) {
            IMethod[] methods = [.. methodOwner.Methods.Where(method => !method.MetadataToken.IsNil
                && string.Equals(method.Name, MethodName, StringComparison.OrdinalIgnoreCase))];
            handles = [.. methods.Select(method => method.MetadataToken)];
            methodNames = [.. methods.Select(method => method.Name)];
            if (handles.Length == 0) {
                WriteError(new ErrorRecord(new ArgumentException($"Method '{MethodName}' was not found."),
                    "MethodNotFound", ErrorCategory.ObjectNotFound, MethodName));
                return;
            }
        }
        else {
            handles = [entity.MetadataToken];
            methodNames = entity is IMethod method ? [method.Name] : [];
        }

        string source = entity is ITypeDefinition type && string.IsNullOrEmpty(MethodName)
            ? decompiler.DecompileTypeAsString(type.FullTypeName)
            : decompiler.DecompileAsString(handles);
        string? typeName = entity is ITypeDefinition definition ? definition.FullName : entity.DeclaringTypeDefinition?.FullName;
        int[] tokens = [.. handles.Select(MetadataTokens.GetToken)];
        if (UseSourceCache)
            DecompiledSourceCache.Store(assemblyPath, cacheIdentity, source, decompiler,
                new DecompiledSourceCache.SourceMetadata(typeName, Array.AsReadOnly(methodNames), Array.AsReadOnly(tokens)));
        WriteComparisonOutput(source, typeName, assemblyPath, methodNames, tokens);
    }

    private void WriteComparisonOutput(string source, string? typeName, string assemblyPath,
        IReadOnlyList<string> methodNames, IReadOnlyList<int> tokens) {
        if (Metadata.IsPresent) {
            WriteObject(new ISpyDecompilationResult {
                AssemblyPath = assemblyPath, TypeName = typeName, Source = source, Success = true,
                MethodNames = [.. methodNames],
                MetadataTokens = [.. tokens]
            });
        }
        else {
            WriteFormattedSource(source, typeName, assemblyPath, method: null);
        }
    }

    private void WriteFormattedSource(string source, string? declaringTypeFullName, string? assemblyPath, MethodBase? method) {
        if (ShouldPostProcessOutput) {
            WriteObject(
                SourceOutputFactory.CreateFromTypeName(
                    source,
                    declaringTypeFullName,
                    assemblyPath: assemblyPath,
                    method: method,
                    preserveUsingDeclarations: false
                ));
            return;
        }

        WriteObject(SourceOutputFactory.CreateFromTypeName(source, declaringTypeFullName));
    }

    private static bool TryResolveTypeInput(object input, out Type? resolvedType) {
        resolvedType = null;

        if (input is PSObject psObject && psObject.BaseObject is not null)
            return TryResolveTypeInput(psObject.BaseObject, out resolvedType);

        if (input is IEnumerable enumerable and not string) {
            foreach (object? item in enumerable) {
                if (item is null) continue;
                if (TryResolveTypeInput(item, out resolvedType)) return true;
            }
            return false;
        }

        if (input is Type inputType) {
            resolvedType = inputType;
            return true;
        }

        if (input is CommandInfo command) {
            command = PowerShellCommandResolver.ResolveAlias(command);

            if (command is CmdletInfo cmdlet) {
                resolvedType = cmdlet.ImplementingType;
                return true;
            }
        }

        return false;
    }

    private static string ResolveAssemblyPath(Type type)
        => type.Assembly.Location;

    private static string GetFullTypeName(Type type) {
        if (type.IsGenericType && !type.IsGenericTypeDefinition)
            type = type.GetGenericTypeDefinition();
        return string.IsNullOrEmpty(type.FullName) ? type.Name : type.FullName;
    }

    private string? GetTypeSource(string assemblyPath, string typeName)
        => GetSource(assemblyPath, "T:" + typeName,
            decompiler => decompiler.DecompileTypeAsString(new FullTypeName(typeName)));

    private string? GetSource(string assemblyPath, string identity, Func<CSharpDecompiler, string> decompile) {
        string path = GetResolvedAssemblyPath(assemblyPath);
        if (UseSourceCache && DecompiledSourceCache.TryGet(path, identity, out string? cached))
            return cached;
        CSharpDecompiler? decompiler = GetDecompilerForAssembly(path);
        if (decompiler is null)
            return null;
        string source = decompile(decompiler);
        if (UseSourceCache)
            DecompiledSourceCache.Store(path, identity, source, decompiler);
        return source;
    }

    protected override void EndProcessing() => Dispose();

    public void Dispose() {
        foreach (CSharpDecompiler decompiler in _decompilerCache.Values)
            DecompilerFactory.Release(decompiler);
        _decompilerCache.Clear();
        GC.SuppressFinalize(this);
    }

    private CSharpDecompiler? GetDecompilerForAssembly(string assemblyPath) {
        if (Decompiler is not null)
            return Decompiler;

        string normalizedPath = GetResolvedAssemblyPath(assemblyPath);
        if (_decompilerCache.TryGetValue(normalizedPath, out CSharpDecompiler? cachedDecompiler)) {
            if (DecompilerFactory.TryGetResolver(cachedDecompiler, out TrackedAssemblyResolver? resolver)
                && resolver is not null && resolver.IsCurrent)
                return cachedDecompiler;
            _decompilerCache.Remove(normalizedPath);
            DecompilerFactory.Release(cachedDecompiler);
        }

        try {
            CSharpDecompiler created;
            if (Settings is not null) {
                DecompilerSettings settings = Settings.Clone();
                // ensure ShowXmlDocumentation is honored when requested
                if (IncludeXml.IsPresent)
                    settings.ShowXmlDocumentation = true;

                created = DecompilerFactory.Create(normalizedPath, settings);
            }
            else {
                // Use the shared CreateDecompiler so default settings/formatting are consistent
                created = ILSpyDecompiler.CreateDecompiler(normalizedPath, useUsingDeclarations: true, showXmlDocumentation: IncludeXml.IsPresent);
            }
            _decompilerCache[normalizedPath] = created;
            return created;
        }
        catch (Exception ex) {
            WriteError(new ErrorRecord(
                ex,
                "DecompilerCreationFailed",
                ErrorCategory.InvalidOperation,
                normalizedPath));
            return null;
        }
    }


    private Assembly? LoadAssembly(string assemblyPath) {
        string normalizedPath = GetResolvedAssemblyPath(assemblyPath);
#if NETSTANDARD2_0
        foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies()) {
            try {
                if (AssemblyInput.PathComparer.Equals(loaded.Location, normalizedPath))
                    return loaded;
            }
            catch {
                // Some dynamic/runtime assemblies throw when Location is queried.
            }
        }

        try {
            return Assembly.LoadFrom(normalizedPath);
        }
        catch (Exception ex) {
            WriteError(new ErrorRecord(
                ex,
                "AssemblyLoadFailed",
                ErrorCategory.ResourceUnavailable,
                assemblyPath));
            return null;
        }
#else
        foreach (Assembly loaded in AssemblyLoadContext.Default.Assemblies) {
            if (AssemblyInput.PathComparer.Equals(loaded.Location, normalizedPath))
                return loaded;
        }

        try {
            return AssemblyLoadContext.Default.LoadFromAssemblyPath(normalizedPath);
        }
        catch (Exception ex) {
            WriteError(new ErrorRecord(
                ex,
                "AssemblyLoadFailed",
                ErrorCategory.ResourceUnavailable,
                assemblyPath));
            return null;
        }
#endif
    }
}
