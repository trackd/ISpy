using ICSharpCode.Decompiler.Documentation;
using ICSharpCode.Decompiler.TypeSystem.Implementation;

namespace ISpy.Utilities;

internal sealed class SnapshotFactory {
    private readonly ICompilation _compilation;
    public SnapshotFactory(ICompilation compilation) => _compilation = compilation;
    private readonly Dictionary<IType, ISpyTypeReference> _types = new(TypeReferenceComparer.Instance);
    private readonly Dictionary<IModule, ISpyAssemblyScope> _assemblies = new();

    public ISpyTypeReference TypeReference(IType type) {
        if (_types.TryGetValue(type, out ISpyTypeReference? cached)) return cached;
        ISpyTypeReference snapshot = CreateTypeReference(type);
        _types.Add(type, snapshot);
        return snapshot;
    }

    private ISpyTypeReference CreateTypeReference(IType type) => new() {
        Name = type.Name,
        Namespace = type.Namespace,
        FullName = type.FullName,
        ReflectionName = type.ReflectionName,
        DefinitionIdentity = type.GetDefinition() is { MetadataToken.IsNil: false } definition
            ? IdStringProvider.GetIdString(definition) : null,
        Assembly = type.GetDefinition()?.ParentModule is IModule module ? AssemblyScope(module) : null,
        Kind = type.Kind,
        Nullability = type.Nullability,
        IsReferenceType = type.IsReferenceType,
        ArrayRank = type is ArrayType array ? array.Dimensions : null,
        ElementType = type is TypeWithElementType element ? TypeReference(element.ElementType) : null,
        GenericArguments = type.TypeArguments.Count == 0 ? [] : ReadOnly(type.TypeArguments.Select(TypeReference).ToArray()),
        TupleElements = type is TupleType tuple
            ? ReadOnly(tuple.ElementTypes.Select((element, index) => new ISpyTupleElement {
                Name = tuple.ElementNames.IsDefaultOrEmpty ? null : tuple.ElementNames[index], Type = TypeReference(element)
            }).ToArray()) : [],
        FunctionPointer = type is FunctionPointerType pointer ? new ISpyFunctionPointer {
            CallingConvention = pointer.CallingConvention,
            CustomCallingConventions = ReadOnly(pointer.CustomCallingConventions.Select(TypeReference).ToArray()),
            ReturnType = TypeReference(pointer.ReturnType),
            ReturnIsRefReadOnly = pointer.ReturnIsRefReadOnly,
            ParameterTypes = ReadOnly(pointer.ParameterTypes.Select(TypeReference).ToArray()),
            ParameterReferenceKinds = ReadOnly(pointer.ParameterReferenceKinds.ToArray())
        } : null,
        RuntimeType = type switch {
            TupleType runtimeTuple => TypeReference(runtimeTuple.UnderlyingType),
            { Kind: TypeKind.Dynamic } => TypeReference(_compilation.FindType(KnownTypeCode.Object)),
            { Kind: TypeKind.NInt } => TypeReference(_compilation.FindType(KnownTypeCode.IntPtr)),
            { Kind: TypeKind.NUInt } => TypeReference(_compilation.FindType(KnownTypeCode.UIntPtr)),
            _ => null
        }
    };

    public ISpyTypeSnapshot TypeSnapshot(ITypeDefinition type, string? source,
        IReadOnlyDictionary<string, ISpyMemberSnapshot> members, bool publicOnly) {
        string identity = IdStringProvider.GetIdString(type);
        return new() {
            Identity = identity,
            FullName = identity[2..],
            Name = type.Name,
            EntityKind = ISpyEntityKind.Type,
            Source = source,
            Namespace = type.Namespace,
            DeclaringType = type.DeclaringTypeDefinition is null ? null : TypeReference(type.DeclaringTypeDefinition),
            Accessibility = type.Accessibility,
            IsStatic = type.IsStatic,
            IsAbstract = type.IsAbstract,
            IsSealed = type.IsSealed,
            Attributes = Attributes(type.GetAttributes()),
            Kind = type.Kind,
            IsRecord = type.IsRecord,
            IsReadOnly = type.IsReadOnly,
            IsByRefLike = type.IsByRefLike,
            EnumUnderlyingType = type.EnumUnderlyingType is IType underlying ? TypeReference(underlying) : null,
            BaseTypes = ReadOnly(type.DirectBaseTypes.Select(TypeReference).ToArray()),
            GenericParameters = GenericParameters(type.TypeParameters),
            Members = members,
            NestedTypes = ReadOnly(type.NestedTypes.Where(nested => !publicOnly || AssemblyComparison.IsVisible(nested))
                .Select(TypeReference).ToArray())
        };
    }

    public ISpyMemberSnapshot Member(IMember member, string? source = null, bool publicOnly = false) {
        string identity = IdStringProvider.GetIdString(member);
        return new() {
            Identity = identity,
            FullName = identity[2..],
            Name = member.Name,
            EntityKind = member switch {
                IProperty => ISpyEntityKind.Property,
                IField => ISpyEntityKind.Field,
                IEvent => ISpyEntityKind.Event,
                _ => ISpyEntityKind.Method
            },
            Source = source,
            Namespace = member.Namespace,
            DeclaringType = TypeReference(member.DeclaringType),
            Accessibility = member.Accessibility,
            IsStatic = member.IsStatic,
            IsAbstract = member.IsAbstract,
            IsSealed = member.IsSealed,
            Attributes = Attributes(member.GetAttributes()),
            Type = TypeReference(member.ReturnType),
            Parameters = member is IParameterizedMember { Parameters.Count: > 0 } parameterized
                ? ReadOnly(parameterized.Parameters.Select(Parameter).ToArray()) : [],
            GenericParameters = member is IMethod method ? GenericParameters(method.TypeParameters) : [],
            Accessors = member is IProperty or IEvent
                ? ReadOnly(GetAccessors(member).Where(accessor => !publicOnly || AssemblyComparison.IsVisible(accessor))
                    .Select(accessor => Member(accessor)).ToArray()) : [],
            ReturnTypeAttributes = member is IMethod returnMethod ? Attributes(returnMethod.GetReturnTypeAttributes()) : [],
            ExplicitInterfaceImplementations = ReadOnly(member.ExplicitlyImplementedInterfaceMembers
                .Select(IdStringProvider.GetIdString).OrderBy(identity => identity, StringComparer.Ordinal).ToArray()),
            IsVirtual = member.IsVirtual,
            IsOverride = member.IsOverride,
            IsReadOnly = member is IField { IsReadOnly: true },
            IsVolatile = member is IField { IsVolatile: true },
            IsConst = member is IField { IsConst: true },
            ConstantValue = member is IField { IsConst: true } field ? DetachedValue(field.GetConstantValue(true)) : null,
            IsConstructor = member is IMethod { IsConstructor: true },
            IsOperator = member is IMethod { IsOperator: true },
            IsExtensionMethod = member is IMethod { IsExtensionMethod: true },
            IsInitOnly = member is IMethod { IsInitOnly: true },
            IsIndexer = member is IProperty { IsIndexer: true },
            ReturnTypeIsRefReadOnly = member switch {
                IMethod refMethod => refMethod.ReturnTypeIsRefReadOnly,
                IProperty property => property.ReturnTypeIsRefReadOnly,
                IField refField => refField.ReturnTypeIsRefReadOnly,
                _ => false
            },
            AccessorKind = member is IMethod accessor ? accessor.AccessorKind : 0
        };
    }

    private static IEnumerable<IMethod> GetAccessors(IMember member) {
        if (member is IProperty property) {
            if (property.Getter is not null) yield return property.Getter;
            if (property.Setter is not null) yield return property.Setter;
        }
        if (member is IEvent @event) {
            if (@event.AddAccessor is not null) yield return @event.AddAccessor;
            if (@event.RemoveAccessor is not null) yield return @event.RemoveAccessor;
            if (@event.InvokeAccessor is not null) yield return @event.InvokeAccessor;
        }
    }

    private ISpyParameterSnapshot Parameter(IParameter parameter, int position) => new() {
        Name = parameter.Name,
        Position = position,
        Type = TypeReference(parameter.Type),
        ReferenceKind = parameter.ReferenceKind,
        Lifetime = parameter.Lifetime,
        IsParams = parameter.IsParams,
        IsOptional = parameter.IsOptional,
        HasDefaultValue = parameter.HasConstantValueInSignature,
        DefaultValue = parameter.HasConstantValueInSignature ? DetachedValue(parameter.GetConstantValue(true)) : null,
        Attributes = Attributes(parameter.GetAttributes())
    };

    private IReadOnlyList<ISpyGenericParameter> GenericParameters(IReadOnlyList<ITypeParameter> parameters)
        => parameters.Count == 0 ? [] : ReadOnly(parameters.Select(parameter => new ISpyGenericParameter {
            Name = parameter.Name,
            Position = parameter.Index,
            Variance = parameter.Variance,
            HasDefaultConstructorConstraint = parameter.HasDefaultConstructorConstraint,
            HasReferenceTypeConstraint = parameter.HasReferenceTypeConstraint,
            HasValueTypeConstraint = parameter.HasValueTypeConstraint,
            HasUnmanagedConstraint = parameter.HasUnmanagedConstraint,
            AllowsRefLikeType = parameter.AllowsRefLikeType,
            NullabilityConstraint = parameter.NullabilityConstraint,
            TypeConstraints = ReadOnly(parameter.TypeConstraints.Select(constraint => TypeReference(constraint.Type)).ToArray())
        }).ToArray());

    public IReadOnlyList<ISpyAttributeSnapshot> Attributes(IEnumerable<IAttribute> attributes)
        => ReadOnly(attributes.Select(attribute => {
            if (attribute.HasDecodeErrors)
                throw new InvalidOperationException($"Cannot decode attribute {attribute.AttributeType.FullName}.");
            return new ISpyAttributeSnapshot {
                Type = TypeReference(attribute.AttributeType),
                ConstructorIdentity = attribute.Constructor is null || attribute.Constructor.MetadataToken.IsNil
                    ? null : IdStringProvider.GetIdString(attribute.Constructor),
                ConstructorArguments = attribute.FixedArguments.IsDefaultOrEmpty ? [] : ReadOnly(attribute.FixedArguments.Select(argument => new ISpyAttributeArgument {
                    Type = TypeReference(argument.Type), Value = DetachedValue(argument.Value)
                }).ToArray()),
                NamedArguments = attribute.NamedArguments.IsDefaultOrEmpty ? [] : ReadOnly(attribute.NamedArguments.Select(argument => new ISpyNamedAttributeArgument {
                    Name = argument.Name ?? string.Empty, Kind = argument.Kind,
                    Type = TypeReference(argument.Type), Value = DetachedValue(argument.Value)
                }).ToArray())
            };
        }).ToArray());

    private object? DetachedValue(object? value) => value switch {
        IType type => TypeReference(type),
        ImmutableArray<CustomAttributeTypedArgument<IType>> array => ReadOnly(array.Select(argument => new ISpyAttributeArgument {
            Type = TypeReference(argument.Type), Value = DetachedValue(argument.Value)
        }).ToArray()),
        null or string or bool or char or byte or sbyte or short or ushort or int or uint or long or ulong
            or float or double or decimal or DateTime => value,
        _ => throw new InvalidOperationException($"Unsupported metadata constant type: {value.GetType().FullName}")
    };

    private ISpyAssemblyScope AssemblyScope(IModule module) {
        if (_assemblies.TryGetValue(module, out ISpyAssemblyScope? scope)) return scope;
        var name = new AssemblyName(module.FullAssemblyName);
        scope = new ISpyAssemblyScope {
            Name = name.Name ?? string.Empty, Culture = name.CultureName ?? string.Empty,
            PublicKeyToken = HexEncoding.Encode(name.GetPublicKeyToken() ?? [])
        };
        _assemblies.Add(module, scope);
        return scope;
    }

    private static IReadOnlyList<T> ReadOnly<T>(T[] values) => values.Length == 0 ? Array.Empty<T>() : Array.AsReadOnly(values);

    // ILSpy type equality can ignore annotations. Only reuse the exact same type object.
    private sealed class TypeReferenceComparer : IEqualityComparer<IType> {
        internal static readonly TypeReferenceComparer Instance = new();
        public bool Equals(IType? left, IType? right) => ReferenceEquals(left, right);
        public int GetHashCode(IType type) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(type);
    }
}
