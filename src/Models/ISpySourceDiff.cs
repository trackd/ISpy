namespace ISpy.Models;

public enum ISpyDiffLineKind { Context, Added, Removed }

/// <summary>A unified diff of normalized, decompiled declaration snippets.</summary>
public sealed record ISpySourceDiff {
    public string ReferenceLabel { get; internal init; } = string.Empty;
    public string DifferenceLabel { get; internal init; } = string.Empty;
    public IReadOnlyList<ISpyDiffHunk> Hunks { get; internal init; } = [];
    public string UnifiedDiff { get; internal init; } = string.Empty;
    /// <summary>True when a bounded-memory replacement block was used instead of a shortest edit sequence.</summary>
    public bool IsCoarse { get; internal init; }
}

public sealed record ISpyDiffHunk {
    public int ReferenceStart { get; internal init; }
    public int ReferenceCount { get; internal init; }
    public int DifferenceStart { get; internal init; }
    public int DifferenceCount { get; internal init; }
    public IReadOnlyList<ISpyDiffLine> Lines { get; internal init; } = [];
}

public sealed record ISpyDiffLine {
    public ISpyDiffLineKind Kind { get; internal init; }
    public string Text { get; internal init; } = string.Empty;
    public int? ReferenceLine { get; internal init; }
    public int? DifferenceLine { get; internal init; }
}
