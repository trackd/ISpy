namespace ISpy.Models;

public enum ISpyChangeKind { Added, Removed, Modified }
public enum ISpyEntityKind { Assembly, AssemblyAttributes, Reference, Type, Method, Property, Field, Event, Parameter, Attribute, AttributeArgument, GenericParameter, Accessor }
public enum ISpyContractChange { Declaration, Type, Name, Accessibility, Optionality, DefaultValue, ReferenceKind, Nullability, Modifiers, Attributes, Value, Constraints, AssemblyIdentity, Source, Other }
public enum ISpyComparisonMode { MetadataAndSource, MetadataOnly }

/// <summary>A machine-readable difference between two assembly snapshots.</summary>
public sealed class ISpyAssemblyChange {
    public int SchemaVersion { get; } = 2;
    public ISpyChangeKind ChangeKind { get; internal set; }
    public ISpyEntityKind EntityKind { get; internal set; }
    public ISpyComparisonMode Mode { get; internal set; }
    public bool PublicOnly { get; internal set; }
    public bool HasMetadataChanges { get; internal set; }
    public bool HasSourceChanges { get; internal set; }
    public string Identity { get; internal set; } = string.Empty;
    public ISpySnapshot? Before { get; internal set; }
    public ISpySnapshot? After { get; internal set; }
    public IReadOnlyList<ISpyDifference> Differences { get; internal set; } = [];
    public ISpySourceDiff? SourceDiff { get; internal set; }
    public string ReferencePath { get; internal set; } = string.Empty;
    public string DifferencePath { get; internal set; } = string.Empty;
}

/// <summary>A changed property path with typed values, rather than a textual diff to parse.</summary>
public record ISpyValueChange {
    internal ISpyDifference? Structured { get; init; }
    public ISpyChangeKind ChangeKind { get; internal init; }
    public object? Before { get; internal init; }
    public object? After { get; internal init; }
    public string Path { get; internal init; } = string.Empty;
    public override string ToString() => ChangeKind switch {
        ISpyChangeKind.Added => $"Added: {After ?? "(null)"}",
        ISpyChangeKind.Removed => $"Removed: {Before ?? "(null)"}",
        _ => $"Modified: {Before ?? "(null)"} -> {After ?? "(null)"}"
    };
}

/// <summary>Side-specific pointers when semantic collection matching moves an entry.</summary>
public sealed record ISpyMappedValueChange : ISpyValueChange {
    public string? BeforePath { get; internal init; }
    public string? AfterPath { get; internal init; }
    public override string ToString() => base.ToString();
}

/// <summary>Detached snapshot data. No live decompiler, reflection handles or assembly file is retained.</summary>
public abstract record ISpySnapshot {
    public string Identity { get; internal init; } = string.Empty;
    public string Name { get; internal init; } = string.Empty;
    public string FullName { get; internal init; } = string.Empty;
    public ISpyEntityKind EntityKind { get; internal init; }
    public string? Source { get; internal init; }
}

public abstract record ISpyDeclarationSnapshot : ISpySnapshot {
    public string Namespace { get; internal init; } = string.Empty;
    public ISpyTypeReference? DeclaringType { get; internal init; }
    public Accessibility Accessibility { get; internal init; }
    public bool IsStatic { get; internal init; }
    public bool IsAbstract { get; internal init; }
    public bool IsSealed { get; internal init; }
    public IReadOnlyList<ISpyAttributeSnapshot> Attributes { get; internal init; } = [];
}

public sealed record ISpyTypeSnapshot : ISpyDeclarationSnapshot {
    public override string ToString() => $"{Accessibility.ToString().ToLowerInvariant()} {(IsStatic ? "static " : string.Empty)}{Kind.ToString().ToLowerInvariant()} {Namespace}{(Namespace.Length == 0 ? string.Empty : ".")}{Name}";
    public TypeKind Kind { get; internal init; }
    public bool IsRecord { get; internal init; }
    public bool IsReadOnly { get; internal init; }
    public bool IsByRefLike { get; internal init; }
    public ISpyTypeReference? EnumUnderlyingType { get; internal init; }
    public IReadOnlyList<ISpyTypeReference> BaseTypes { get; internal init; } = [];
    public IReadOnlyList<ISpyGenericParameter> GenericParameters { get; internal init; } = [];
    public IReadOnlyDictionary<string, ISpyMemberSnapshot> Members { get; internal init; }
        = new ReadOnlyDictionary<string, ISpyMemberSnapshot>(new Dictionary<string, ISpyMemberSnapshot>());
    public IReadOnlyList<ISpyTypeReference> NestedTypes { get; internal init; } = [];
}

public sealed record ISpyMemberSnapshot : ISpyDeclarationSnapshot {
    public override string ToString() => SnapshotDisplay.Member(this);
    /// <summary>Method return type, or the value type of a field, property or event.</summary>
    public ISpyTypeReference Type { get; internal init; } = new();
    public IReadOnlyList<ISpyParameterSnapshot> Parameters { get; internal init; } = [];
    public IReadOnlyList<ISpyGenericParameter> GenericParameters { get; internal init; } = [];
    public IReadOnlyList<ISpyMemberSnapshot> Accessors { get; internal init; } = [];
    public IReadOnlyList<ISpyAttributeSnapshot> ReturnTypeAttributes { get; internal init; } = [];
    public IReadOnlyList<string> ExplicitInterfaceImplementations { get; internal init; } = [];
    public bool IsVirtual { get; internal init; }
    public bool IsOverride { get; internal init; }
    public bool IsReadOnly { get; internal init; }
    public bool IsVolatile { get; internal init; }
    public bool IsConst { get; internal init; }
    public object? ConstantValue { get; internal init; }
    public bool IsConstructor { get; internal init; }
    public bool IsOperator { get; internal init; }
    public bool IsExtensionMethod { get; internal init; }
    public bool IsInitOnly { get; internal init; }
    public bool IsIndexer { get; internal init; }
    public bool ReturnTypeIsRefReadOnly { get; internal init; }
    public MethodSemanticsAttributes AccessorKind { get; internal init; }
}

public sealed record ISpyTypeReference {
    public override string ToString() => SnapshotDisplay.TypeName(this);
    public string Name { get; internal init; } = string.Empty;
    public string Namespace { get; internal init; } = string.Empty;
    public string FullName { get; internal init; } = string.Empty;
    public string ReflectionName { get; internal init; } = string.Empty;
    public string? DefinitionIdentity { get; internal init; }
    public ISpyAssemblyScope? Assembly { get; internal init; }
    public TypeKind Kind { get; internal init; }
    public Nullability Nullability { get; internal init; }
    public bool? IsReferenceType { get; internal init; }
    public int? ArrayRank { get; internal init; }
    public ISpyTypeReference? ElementType { get; internal init; }
    public IReadOnlyList<ISpyTypeReference> GenericArguments { get; internal init; } = [];
    public IReadOnlyList<ISpyTupleElement> TupleElements { get; internal init; } = [];
    public ISpyFunctionPointer? FunctionPointer { get; internal init; }
    public ISpyTypeReference? RuntimeType { get; internal init; }
}

/// <summary>Defining assembly scope; version binding policy is assessed separately.</summary>
public sealed record ISpyAssemblyScope {
    public string Name { get; internal init; } = string.Empty;
    public string Culture { get; internal init; } = string.Empty;
    public string PublicKeyToken { get; internal init; } = string.Empty;
}

public sealed record ISpyTupleElement {
    public string? Name { get; internal init; }
    public ISpyTypeReference Type { get; internal init; } = new();
}

public sealed record ISpyFunctionPointer {
    public SignatureCallingConvention CallingConvention { get; internal init; }
    public IReadOnlyList<ISpyTypeReference> CustomCallingConventions { get; internal init; } = [];
    public ISpyTypeReference ReturnType { get; internal init; } = new();
    public bool ReturnIsRefReadOnly { get; internal init; }
    public IReadOnlyList<ISpyTypeReference> ParameterTypes { get; internal init; } = [];
    public IReadOnlyList<ReferenceKind> ParameterReferenceKinds { get; internal init; } = [];
}

public sealed record ISpyParameterSnapshot {
    public string Name { get; internal init; } = string.Empty;
    public int Position { get; internal init; }
    public ISpyTypeReference Type { get; internal init; } = new();
    public ReferenceKind ReferenceKind { get; internal init; }
    public LifetimeAnnotation Lifetime { get; internal init; }
    public bool IsParams { get; internal init; }
    public bool IsOptional { get; internal init; }
    public bool HasDefaultValue { get; internal init; }
    public object? DefaultValue { get; internal init; }
    public IReadOnlyList<ISpyAttributeSnapshot> Attributes { get; internal init; } = [];
}

public sealed record ISpyGenericParameter {
    public string Name { get; internal init; } = string.Empty;
    public int Position { get; internal init; }
    public VarianceModifier Variance { get; internal init; }
    public bool HasDefaultConstructorConstraint { get; internal init; }
    public bool HasReferenceTypeConstraint { get; internal init; }
    public bool HasValueTypeConstraint { get; internal init; }
    public bool HasUnmanagedConstraint { get; internal init; }
    public bool AllowsRefLikeType { get; internal init; }
    public Nullability NullabilityConstraint { get; internal init; }
    public IReadOnlyList<ISpyTypeReference> TypeConstraints { get; internal init; } = [];
}

public sealed record ISpyAttributeSnapshot {
    public ISpyTypeReference Type { get; internal init; } = new();
    public string? ConstructorIdentity { get; internal init; }
    public IReadOnlyList<ISpyAttributeArgument> ConstructorArguments { get; internal init; } = [];
    public IReadOnlyList<ISpyNamedAttributeArgument> NamedArguments { get; internal init; } = [];
}

public sealed record ISpyAttributeArgument {
    public ISpyTypeReference Type { get; internal init; } = new();
    public object? Value { get; internal init; }
}

public sealed record ISpyNamedAttributeArgument {
    public string Name { get; internal init; } = string.Empty;
    public CustomAttributeNamedArgumentKind Kind { get; internal init; }
    public ISpyTypeReference Type { get; internal init; } = new();
    public object? Value { get; internal init; }
}

public sealed record ISpyAssemblySnapshot : ISpySnapshot {
    public override string ToString() => EntityKind == ISpyEntityKind.AssemblyAttributes ? "Assembly attributes" : $"{Name}, Version={Version}";
    public Version Version { get; internal init; } = new();
    public string Culture { get; internal init; } = string.Empty;
    public string PublicKeyToken { get; internal init; } = string.Empty;
    public IReadOnlyList<ISpyAttributeSnapshot> Attributes { get; internal init; } = [];
    public IReadOnlyList<ISpyAttributeSnapshot> ModuleAttributes { get; internal init; } = [];
}

public sealed record ISpyReferenceSnapshot : ISpySnapshot {
    public override string ToString() => $"{Name}, Version={Version}";
    public Version Version { get; internal init; } = new();
    public string Culture { get; internal init; } = string.Empty;
    public string PublicKeyOrToken { get; internal init; } = string.Empty;
    public AssemblyFlags Flags { get; internal init; }
}
