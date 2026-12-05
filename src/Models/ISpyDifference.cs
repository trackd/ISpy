namespace ISpy.Models;

/// <summary>A semantic difference over detached ILSpy metadata, independent of snapshot navigation syntax.</summary>
public record ISpyDifference {
    public ISpyChangeKind ChangeKind { get; internal init; }
    public ISpyEntityKind EntityKind { get; internal init; }
    public ISpyContractChange Change { get; internal init; }
    public string FullName { get; internal init; } = string.Empty;
    public ISpyTypeReference? DeclaringType { get; internal init; }
    public ISpyDifferenceTarget? Target { get; internal init; }
    public object? Before { get; internal init; }
    public object? After { get; internal init; }
    public override string ToString() => ChangeKind switch {
        ISpyChangeKind.Added => $"Added {Change}: {After ?? "(null)"}",
        ISpyChangeKind.Removed => $"Removed {Change}: {Before ?? "(null)"}",
        _ => $"Modified {Change}: {Before ?? "(null)"} -> {After ?? "(null)"}"
    };
}

/// <summary>Exact snapshot locations, available only when diagnostic metadata is requested.</summary>
public sealed record ISpyDetailedDifference : ISpyDifference {
    public string Path { get; internal init; } = string.Empty;
    public string? BeforePath { get; internal init; }
    public string? AfterPath { get; internal init; }
    public override string ToString() => base.ToString();
}

public abstract record ISpyDifferenceTarget;
public sealed record ISpyParameterTarget : ISpyDifferenceTarget {
    public string Name { get; internal init; } = string.Empty;
    public int Position { get; internal init; }
}
public sealed record ISpyGenericParameterTarget : ISpyDifferenceTarget {
    public string Name { get; internal init; } = string.Empty;
    public int Position { get; internal init; }
}
public sealed record ISpyAttributeTarget : ISpyDifferenceTarget {
    public ISpyTypeReference Type { get; internal init; } = new();
    public string? ConstructorIdentity { get; internal init; }
    public ISpyParameterTarget? Parameter { get; internal init; }
}
public sealed record ISpyAttributeArgumentTarget : ISpyDifferenceTarget {
    public ISpyAttributeTarget Attribute { get; internal init; } = new();
    public string? Name { get; internal init; }
    public int? Position { get; internal init; }
    public IReadOnlyList<int> ElementIndices { get; internal init; } = [];
    public CustomAttributeNamedArgumentKind? Kind { get; internal init; }
}
