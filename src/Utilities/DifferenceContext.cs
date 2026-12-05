namespace ISpy.Utilities;

/// <summary>Tracks actual metadata objects while traversing; no pointer or declaration-name parsing.</summary>
internal struct DifferenceContext {
    private ISpySnapshot? _declaration;
    private ISpyParameterSnapshot? _parameter;
    private ISpyGenericParameter? _generic;
    private ISpyAttributeSnapshot? _attribute;
    private ISpyNamedAttributeArgument? _namedArgument;
    private bool _argument;
    private int _argumentPosition;
    private List<int>? _argumentElements;
    private bool _type;
    private string? _property;

    public void Visit(object? value, string? property, int index) {
        if (property is not null) _property = property;
        switch (value) {
            case ISpySnapshot declaration: _declaration = declaration; break;
            case ISpyParameterSnapshot parameter: _parameter = parameter; break;
            case ISpyGenericParameter generic: _generic = generic; break;
            case ISpyAttributeSnapshot attribute: _attribute = attribute; break;
            case ISpyNamedAttributeArgument named: _namedArgument = named; _argument = true; break;
            case ISpyAttributeArgument:
                if (_argument) (_argumentElements ??= []).Add(index);
                else { _argument = true; _argumentPosition = index; }
                break;
            case ISpyTypeReference: _type = true; break;
        }
    }

    public ISpyDifference Create(ISpyChangeKind kind, object? before, object? after) {
        ISpyEntityKind entityKind = _declaration?.EntityKind ?? ISpyEntityKind.Assembly;
        ISpyDifferenceTarget? target = null;
        ISpyParameterTarget? parameter = _parameter is null ? null
            : new ISpyParameterTarget { Name = _parameter.Name, Position = _parameter.Position };
        if (_attribute is not null) {
            var attribute = new ISpyAttributeTarget { Type = _attribute.Type,
                ConstructorIdentity = _attribute.ConstructorIdentity, Parameter = parameter };
            entityKind = _argument ? ISpyEntityKind.AttributeArgument : ISpyEntityKind.Attribute;
            target = _argument ? new ISpyAttributeArgumentTarget { Attribute = attribute,
                Name = _namedArgument?.Name, Kind = _namedArgument?.Kind,
                Position = _namedArgument is null ? _argumentPosition : null,
                ElementIndices = _argumentElements is null ? [] : _argumentElements.AsReadOnly() } : attribute;
        }
        else if (parameter is not null) { entityKind = ISpyEntityKind.Parameter; target = parameter; }
        else if (_generic is not null) {
            entityKind = ISpyEntityKind.GenericParameter;
            target = new ISpyGenericParameterTarget { Name = _generic.Name, Position = _generic.Position };
        }
        else if (_declaration is ISpyMemberSnapshot { AccessorKind: not 0 }) entityKind = ISpyEntityKind.Accessor;

        return new ISpyDifference {
            ChangeKind = kind, EntityKind = entityKind, Change = Classify(before, after),
            FullName = _declaration?.FullName ?? string.Empty,
            DeclaringType = (_declaration as ISpyDeclarationSnapshot)?.DeclaringType,
            Target = target, Before = before, After = after
        };
    }

    private ISpyContractChange Classify(object? before, object? after) {
        if ((before ?? after) is ISpySnapshot or ISpyParameterSnapshot or ISpyGenericParameter or ISpyAttributeSnapshot)
            return ISpyContractChange.Declaration;
        return _property switch {
            nameof(ISpySnapshot.Source) => ISpyContractChange.Source,
            nameof(ISpyDeclarationSnapshot.Accessibility) => ISpyContractChange.Accessibility,
            nameof(ISpyParameterSnapshot.IsOptional) => ISpyContractChange.Optionality,
            nameof(ISpyParameterSnapshot.DefaultValue) or nameof(ISpyParameterSnapshot.HasDefaultValue) => ISpyContractChange.DefaultValue,
            nameof(ISpyParameterSnapshot.ReferenceKind) => ISpyContractChange.ReferenceKind,
            nameof(ISpyTypeReference.Nullability) or nameof(ISpyGenericParameter.NullabilityConstraint) => ISpyContractChange.Nullability,
            nameof(ISpySnapshot.Name) when !_type && _attribute is null => ISpyContractChange.Name,
            _ when _attribute is not null => ISpyContractChange.Attributes,
            _ when _generic is not null => ISpyContractChange.Constraints,
            _ when _type => ISpyContractChange.Type,
            nameof(ISpySnapshot.Name) or nameof(ISpySnapshot.FullName) or nameof(ISpySnapshot.Identity) => ISpyContractChange.Name,
            nameof(ISpyDeclarationSnapshot.IsStatic) or nameof(ISpyDeclarationSnapshot.IsAbstract) or nameof(ISpyDeclarationSnapshot.IsSealed)
                or nameof(ISpyMemberSnapshot.IsVirtual) or nameof(ISpyMemberSnapshot.IsReadOnly) or nameof(ISpyMemberSnapshot.IsInitOnly)
                or nameof(ISpyParameterSnapshot.IsParams) or nameof(ISpyParameterSnapshot.Lifetime) => ISpyContractChange.Modifiers,
            nameof(ISpyMemberSnapshot.ConstantValue) => ISpyContractChange.Value,
            nameof(ISpyTypeSnapshot.Kind) => ISpyContractChange.Type,
            _ when _declaration is ISpyAssemblySnapshot or ISpyReferenceSnapshot => ISpyContractChange.AssemblyIdentity,
            _ => ISpyContractChange.Other
        };
    }

    public static IReadOnlyList<ISpyDifference> Project(IReadOnlyList<ISpyValueChange> values, bool includeMetadata) {
        var output = new ISpyDifference[values.Count];
        for (int i = 0; i < values.Count; i++) {
            ISpyValueChange value = values[i];
            ISpyDifference difference = value.Structured ?? throw new InvalidOperationException("Missing metadata traversal context.");
            output[i] = includeMetadata ? new ISpyDetailedDifference {
                ChangeKind = difference.ChangeKind, EntityKind = difference.EntityKind, Change = difference.Change,
                FullName = difference.FullName, DeclaringType = difference.DeclaringType, Target = difference.Target,
                Before = difference.Before, After = difference.After, Path = value.Path,
                BeforePath = (value as ISpyMappedValueChange)?.BeforePath,
                AfterPath = (value as ISpyMappedValueChange)?.AfterPath
            } : difference;
        }
        return Array.AsReadOnly(output);
    }
}
