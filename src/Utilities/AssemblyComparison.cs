using ICSharpCode.Decompiler.CSharp.Syntax;
using ICSharpCode.Decompiler.Documentation;

namespace ISpy.Utilities;

internal static class AssemblyComparison {
    public static SortedDictionary<string, ISpySnapshot> Read(string path, bool publicOnly, bool includeSource,
        CancellationToken cancellationToken) {
        var entries = new SortedDictionary<string, ISpySnapshot>(StringComparer.Ordinal);
        var settings = new DecompilerSettings {
            ThrowOnAssemblyResolveErrors = true,
            UseDebugSymbols = false,
            ShowXmlDocumentation = false,
            UsingDeclarations = false
        };
        CSharpDecompiler decompiler = DecompilerFactory.Create(path, settings);
        var factory = new SnapshotFactory(decompiler.TypeSystem);
        using IDisposable lifetime = DecompilerFactory.Lifetime(decompiler);
        decompiler.CancellationToken = cancellationToken;

        // Decompile each top-level type once. Nested types are already part of that AST.
        foreach (ITypeDefinition type in decompiler.TypeSystem.MainModule.TypeDefinitions) {
            cancellationToken.ThrowIfCancellationRequested();
            if (type.Name == "<Module>" || (publicOnly && !IsVisible(type)))
                continue;

            if (!includeSource) {
                AddMetadataType(entries, type, publicOnly, factory);
                continue;
            }
            if (type.DeclaringTypeDefinition is not null)
                continue;

            SyntaxTree tree = decompiler.DecompileType(type.FullTypeName);
            if (decompiler.Errors.Count != 0)
                throw new InvalidOperationException($"Decompilation failed for {type.FullName}.", decompiler.Errors[0]);
            EntityDeclaration[] roots = tree.Descendants.OfType<EntityDeclaration>()
                .Where(declaration => declaration is TypeDeclaration or DelegateDeclaration && declaration.Parent is not TypeDeclaration)
                .ToArray();
            foreach (EntityDeclaration declaration in roots)
                AddDeclaration(entries, declaration, publicOnly, factory);
        }

        // Decompiled C# also hides entire generated implementation types in IncludeAll mode.
        if (includeSource) {
            foreach (ITypeDefinition type in decompiler.TypeSystem.MainModule.TypeDefinitions) {
                cancellationToken.ThrowIfCancellationRequested();
                if (type.Name != "<Module>" && (!publicOnly || IsVisible(type))
                    && !entries.ContainsKey(IdStringProvider.GetIdString(type)))
                    AddMetadataType(entries, type, publicOnly, factory);
            }
        }

        // Assembly attributes and references are not represented by type declarations.
        AssemblyName assemblyName = AssemblyName.GetAssemblyName(path);
        entries.Add("A:Identity", new ISpyAssemblySnapshot {
            Identity = "A:Identity", Name = assemblyName.Name ?? string.Empty, FullName = assemblyName.Name ?? string.Empty, EntityKind = ISpyEntityKind.Assembly,
            Version = assemblyName.Version ?? new Version(), Culture = assemblyName.CultureName ?? string.Empty,
            PublicKeyToken = HexEncoding.Encode(assemblyName.GetPublicKeyToken() ?? [])
        });
        entries.Add("A:Attributes", new ISpyAssemblySnapshot {
            Identity = "A:Attributes", Name = "AssemblyAttributes", FullName = assemblyName.Name ?? string.Empty, EntityKind = ISpyEntityKind.AssemblyAttributes,
            Source = includeSource ? RenderSource(decompiler.DecompileModuleAndAssemblyAttributes(), settings.CSharpFormattingOptions) : null,
            Attributes = factory.Attributes(decompiler.TypeSystem.MainModule.GetAssemblyAttributes()),
            ModuleAttributes = factory.Attributes(decompiler.TypeSystem.MainModule.GetModuleAttributes())
        });
        using var stream = File.OpenRead(path);
        using var reader = new PEReader(stream);
        MetadataReader metadata = reader.GetMetadataReader();
        foreach (AssemblyReferenceHandle handle in metadata.AssemblyReferences) {
            System.Reflection.Metadata.AssemblyReference reference = metadata.GetAssemblyReference(handle);
            string name = metadata.GetString(reference.Name);
            string culture = reference.Culture.IsNil ? "neutral" : metadata.GetString(reference.Culture);
            string token = reference.PublicKeyOrToken.IsNil ? "null" : HexEncoding.Encode(metadata.GetBlobBytes(reference.PublicKeyOrToken));
            entries.Add("R:" + name, new ISpyReferenceSnapshot {
                Identity = "R:" + name, Name = name, FullName = name, EntityKind = ISpyEntityKind.Reference,
                Version = reference.Version, Culture = culture, PublicKeyOrToken = token, Flags = reference.Flags
            });
        }

        return entries;
    }

    private static void AddMetadataType(SortedDictionary<string, ISpySnapshot> entries, ITypeDefinition type, bool publicOnly, SnapshotFactory factory) {
        var members = new SortedDictionary<string, ISpyMemberSnapshot>(StringComparer.Ordinal);
        foreach (IMember member in type.Members) {
            if (member.MetadataToken.IsNil || member is IMethod { IsAccessor: true } || (publicOnly && !IsVisible(member)))
                continue;
            string identity = IdStringProvider.GetIdString(member);
            ISpyMemberSnapshot snapshot = entries.TryGetValue(identity, out ISpySnapshot? existing)
                ? (ISpyMemberSnapshot)existing : factory.Member(member, publicOnly: publicOnly);
            members.Add(snapshot.Identity, snapshot);
            entries[snapshot.Identity] = snapshot;
        }
        ISpyTypeSnapshot typeSnapshot = factory.TypeSnapshot(type, null,
            new ReadOnlyDictionary<string, ISpyMemberSnapshot>(members), publicOnly);
        entries.Add(typeSnapshot.Identity, typeSnapshot);
    }

    private static void AddDeclaration(SortedDictionary<string, ISpySnapshot> entries, EntityDeclaration declaration, bool publicOnly, SnapshotFactory factory) {
        // Process a type header after its children have been captured; avoid retaining duplicate whole-type source.
        if (declaration is TypeDeclaration type) {
            foreach (EntityDeclaration member in type.Members)
                AddDeclaration(entries, member, publicOnly, factory);
            type.Members.Clear();
            AddEntity(entries, declaration.GetSymbol() as IEntity, type, publicOnly, factory);
        }
        else if (declaration is FieldDeclaration field) {
            foreach (VariableInitializer variable in field.Variables)
                AddEntity(entries, variable.GetSymbol() as IEntity ?? field.GetSymbol() as IEntity, field, publicOnly, factory);
        }
        else if (declaration is EventDeclaration eventDeclaration) {
            foreach (VariableInitializer variable in eventDeclaration.Variables)
                AddEntity(entries, variable.GetSymbol() as IEntity ?? eventDeclaration.GetSymbol() as IEntity, eventDeclaration, publicOnly, factory);
        }
        else {
            AddEntity(entries, declaration.GetSymbol() as IEntity, declaration, publicOnly, factory);
        }
    }

    private static void AddEntity(SortedDictionary<string, ISpySnapshot> entries, IEntity? entity, AstNode source, bool publicOnly, SnapshotFactory factory) {
        if (entity is null)
            throw new InvalidOperationException($"Cannot identify decompiled declaration: {source}");

        if (publicOnly && !IsVisible(entity))
            return;

        string identity = IdStringProvider.GetIdString(entity);
        string declaration = RenderSource(source);
        if (entity is ITypeDefinition definition) {
            // Include the complete metadata contract, including generated record members and delegate Invoke.
            var members = new SortedDictionary<string, ISpyMemberSnapshot>(StringComparer.Ordinal);
            foreach (IMember member in definition.Members) {
                if (member.MetadataToken.IsNil || member is IMethod { IsAccessor: true } || (publicOnly && !IsVisible(member)))
                    continue;
                string memberIdentity = IdStringProvider.GetIdString(member);
                if (!entries.TryGetValue(memberIdentity, out ISpySnapshot? existing)) {
                    existing = factory.Member(member, publicOnly: publicOnly);
                    entries.Add(memberIdentity, existing);
                }
                members.Add(memberIdentity, (ISpyMemberSnapshot)existing);
            }
            entries.Add(identity, factory.TypeSnapshot(definition, declaration,
                new ReadOnlyDictionary<string, ISpyMemberSnapshot>(members), publicOnly));
        }
        else if (entity is IMember member) {
            entries.Add(identity, factory.Member(member, declaration, publicOnly));
        }
        else {
            throw new InvalidOperationException($"Unsupported declaration kind: {entity.SymbolKind}");
        }
    }

    internal static bool IsVisible(IEntity entity) {
        for (IEntity? current = entity; current is not null; current = current.DeclaringTypeDefinition) {
            if (current.Accessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
                return false;
        }

        return true;
    }

    private static string RenderSource(AstNode source, CSharpFormattingOptions? formatting = null) {
        using var writer = new StringWriter { NewLine = "\n" };
        source.AcceptVisitor(new CSharpOutputVisitor(writer, formatting ?? FormattingOptionsFactory.CreateMono()));
        return writer.ToString();
    }
}
