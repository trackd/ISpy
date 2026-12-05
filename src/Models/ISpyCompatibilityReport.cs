namespace ISpy.Models;

public enum ISpyCompatibilitySeverity { Information, Review, Breaking }
public enum ISpyCompatibilityStatus { NoBreakingChangesDetected, ReviewRequired, BreakingChangesDetected }
[Flags]
public enum ISpyCompatibilityImpact { None = 0, Binary = 1, Source = 2, Behavior = 4, Serialization = 8 }

/// <summary>One rule finding with detached, typed contract evidence.</summary>
public record ISpyCompatibilityFinding {
    public string RuleId { get; internal init; } = string.Empty;
    public ISpyCompatibilitySeverity Severity { get; internal init; }
    public ISpyCompatibilityImpact Impact { get; internal init; }
    public string Identity { get; internal init; } = string.Empty;
    public string Message { get; internal init; } = string.Empty;
    public IReadOnlyList<ISpyCompatibilityChange> Changes { get; internal init; } = [];
    public override string ToString() => $"{Severity}: {Message} [{Identity}]";
}

public sealed record ISpyDetailedCompatibilityFinding : ISpyCompatibilityFinding {
    public ISpyCompatibilityMetadata Metadata { get; internal init; } = new();
    public override string ToString() => base.ToString();
}

public sealed record ISpyCompatibilityMetadata {
    public ISpySnapshot? Before { get; internal init; }
    public ISpySnapshot? After { get; internal init; }
    public IReadOnlyList<ISpyValueChange> Evidence { get; internal init; } = [];
    public IReadOnlyList<ISpyMemberSnapshot> Candidates { get; internal init; } = [];
    public override string ToString() => "Full metadata (expand Before, After, Evidence or Candidates)";
}

public sealed record ISpyCompatibilityChange {
    public string Subject { get; internal init; } = string.Empty;
    public object? Before { get; internal init; }
    public object? After { get; internal init; }
    public override string ToString() => $"{Subject}: {Display(Before)} -> {Display(After)}";
    private static string Display(object? value) => value switch {
        null => "(absent)", string text => text, bool flag => flag ? "true" : "false",
        string[] values => string.Join("; ", values), _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
    };
}

/// <summary>Metadata compatibility assessment, never a proof of behavioral compatibility.</summary>
public sealed class ISpyCompatibilityReport {
    public int SchemaVersion { get; } = 2;
    public string RuleSetVersion { get; } = "2.2";
    public string ReferencePath { get; internal init; } = string.Empty;
    public string DifferencePath { get; internal init; } = string.Empty;
    public string Scope { get; } = "PublicAndProtectedMetadata";
    public IReadOnlyList<ISpyCompatibilityFinding> Findings { get; internal init; } = [];
    public bool HasBreakingChanges => Findings.Any(finding => finding.Severity == ISpyCompatibilitySeverity.Breaking);
    public bool RequiresReview => Findings.Any(finding => finding.Severity == ISpyCompatibilitySeverity.Review);
    public ISpyCompatibilityStatus Status => HasBreakingChanges ? ISpyCompatibilityStatus.BreakingChangesDetected
        : RequiresReview ? ISpyCompatibilityStatus.ReviewRequired : ISpyCompatibilityStatus.NoBreakingChangesDetected;
    public IReadOnlyList<string> Limitations { get; } = Array.AsReadOnly(new[] {
        "Static metadata rules do not prove behavioral, wire-format or consumer-specific compatibility.",
        "Compare matching target-framework/runtime assets; package selection and transitive dependency analysis are external.",
        "Inherited member lookup and type forwarding require review when declarations disappear.",
        "PowerShell binding attributes and serializers are reported as metadata changes, not fully interpreted."
    });
}
