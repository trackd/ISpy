namespace ISpy.Utilities;

internal static class UnifiedSourceDiff {
    private const int ContextLines = 3;
    // Myers trace storage is quadratic in edit distance. Keep unrelated large snippets bounded.
    private const int MaxTraceCells = 2_000_000;
    private readonly record struct Edit(ISpyDiffLineKind Kind, ReadOnlyMemory<char> Text);

    public static ISpySourceDiff? Create(string? before, string? after, string identity, CancellationToken cancellationToken) {
        if (string.Equals(before, after, StringComparison.Ordinal))
            return null;

        ReadOnlyMemory<char>[] oldLines = ReadLines(before);
        ReadOnlyMemory<char>[] newLines = ReadLines(after);
        int prefix = 0;
        while (prefix < oldLines.Length && prefix < newLines.Length && oldLines[prefix].Span.SequenceEqual(newLines[prefix].Span))
            prefix++;
        int suffix = 0;
        while (suffix < oldLines.Length - prefix && suffix < newLines.Length - prefix
            && oldLines[^(suffix + 1)].Span.SequenceEqual(newLines[^(suffix + 1)].Span))
            suffix++;
        if (prefix == oldLines.Length && prefix == newLines.Length)
            return null;

        var edits = new List<Edit>();
        for (int index = 0; index < prefix; index++)
            edits.Add(new Edit(ISpyDiffLineKind.Context, oldLines[index]));
        List<Edit>? core = FindEdits(oldLines, newLines, prefix, suffix, cancellationToken);
        bool coarse = core is null;
        if (core is not null) {
            edits.AddRange(core);
        }
        else {
            for (int index = prefix; index < oldLines.Length - suffix; index++)
                edits.Add(new Edit(ISpyDiffLineKind.Removed, oldLines[index]));
            for (int index = prefix; index < newLines.Length - suffix; index++)
                edits.Add(new Edit(ISpyDiffLineKind.Added, newLines[index]));
        }
        for (int index = oldLines.Length - suffix; index < oldLines.Length; index++)
            edits.Add(new Edit(ISpyDiffLineKind.Context, oldLines[index]));

        string safeIdentity = identity.Replace('\r', ' ').Replace('\n', ' ');
        string referenceLabel = before is null ? "/dev/null" : "a/" + safeIdentity;
        string differenceLabel = after is null ? "/dev/null" : "b/" + safeIdentity;
        IReadOnlyList<ISpyDiffHunk> hunks = BuildHunks(edits, cancellationToken);
        return new ISpySourceDiff {
            ReferenceLabel = referenceLabel, DifferenceLabel = differenceLabel,
            Hunks = hunks, IsCoarse = coarse,
            UnifiedDiff = Render(referenceLabel, differenceLabel, hunks)
        };
    }

    private static ReadOnlyMemory<char>[] ReadLines(string? text) {
        if (text is not { Length: > 0 })
            return [];
        var lines = new List<ReadOnlyMemory<char>>();
        int position = 0;
        while (position < text.Length) {
            int newline = text.AsSpan(position).IndexOfAny('\r', '\n');
            if (newline < 0) {
                lines.Add(text.AsMemory(position));
                break;
            }
            lines.Add(text.AsMemory(position, newline));
            position += newline + 1;
            if (text[position - 1] == '\r' && position < text.Length && text[position] == '\n')
                position++;
        }
        return lines.ToArray();
    }

    private static List<Edit>? FindEdits(ReadOnlyMemory<char>[] before, ReadOnlyMemory<char>[] after, int prefix, int suffix,
        CancellationToken cancellationToken) {
        int oldCount = before.Length - prefix - suffix;
        int newCount = after.Length - prefix - suffix;
        if (oldCount == 0 || newCount == 0) {
            var edits = new List<Edit>(oldCount + newCount);
            for (int index = 0; index < oldCount; index++)
                edits.Add(new Edit(ISpyDiffLineKind.Removed, before[prefix + index]));
            for (int index = 0; index < newCount; index++)
                edits.Add(new Edit(ISpyDiffLineKind.Added, after[prefix + index]));
            return edits;
        }
        var trace = new List<int[]>();
        long cells = 0;
        for (int distance = 0; distance <= oldCount + newCount; distance++) {
            cancellationToken.ThrowIfCancellationRequested();
            cells += 2L * distance + 1;
            if (cells > MaxTraceCells)
                return null;
            var frontier = new int[2 * distance + 1];
            int[] previous = distance == 0 ? [] : trace[distance - 1];
            for (int diagonal = -distance; diagonal <= distance; diagonal += 2) {
                cancellationToken.ThrowIfCancellationRequested();
                int x = distance == 0 ? 0
                    : MoveDown(previous, distance, diagonal)
                        ? previous[diagonal + distance]
                        : previous[diagonal + distance - 2] + 1;
                int y = x - diagonal;
                while (x < oldCount && y < newCount && before[prefix + x].Span.SequenceEqual(after[prefix + y].Span)) {
                    x++;
                    y++;
                }
                frontier[diagonal + distance] = x;
                if (x >= oldCount && y >= newCount) {
                    trace.Add(frontier);
                    return Backtrack(before, after, prefix, oldCount, newCount, trace);
                }
            }
            trace.Add(frontier);
        }
        return null;
    }

    private static bool MoveDown(int[] previous, int distance, int diagonal)
        => diagonal == -distance || (diagonal != distance
            && previous[diagonal + distance - 2] < previous[diagonal + distance]);

    private static List<Edit> Backtrack(ReadOnlyMemory<char>[] before, ReadOnlyMemory<char>[] after, int prefix, int x, int y,
        List<int[]> trace) {
        var edits = new List<Edit>();
        for (int distance = trace.Count - 1; distance > 0; distance--) {
            int diagonal = x - y;
            int[] previous = trace[distance - 1];
            int previousDiagonal = MoveDown(previous, distance, diagonal) ? diagonal + 1 : diagonal - 1;
            int previousX = previous[previousDiagonal + distance - 1];
            int previousY = previousX - previousDiagonal;
            while (x > previousX && y > previousY) {
                edits.Add(new Edit(ISpyDiffLineKind.Context, before[prefix + --x]));
                y--;
            }
            if (x == previousX)
                edits.Add(new Edit(ISpyDiffLineKind.Added, after[prefix + --y]));
            else
                edits.Add(new Edit(ISpyDiffLineKind.Removed, before[prefix + --x]));
        }
        while (x > 0 && y > 0) {
            edits.Add(new Edit(ISpyDiffLineKind.Context, before[prefix + --x]));
            y--;
        }
        edits.Reverse();
        return edits;
    }

    private static ReadOnlyCollection<ISpyDiffHunk> BuildHunks(List<Edit> edits, CancellationToken cancellationToken) {
        var ranges = new List<(int Start, int End)>();
        var oldPositions = new int[edits.Count + 1];
        var newPositions = new int[edits.Count + 1];
        for (int index = 0; index < edits.Count; index++) {
            oldPositions[index + 1] = oldPositions[index] + (edits[index].Kind == ISpyDiffLineKind.Added ? 0 : 1);
            newPositions[index + 1] = newPositions[index] + (edits[index].Kind == ISpyDiffLineKind.Removed ? 0 : 1);
            if (edits[index].Kind == ISpyDiffLineKind.Context)
                continue;
            int start = Math.Max(0, index - ContextLines);
            int end = Math.Min(edits.Count, index + ContextLines + 1);
            if (ranges.Count > 0 && start <= ranges[^1].End) {
                var last = ranges[^1];
                ranges[^1] = (last.Start, end);
            }
            else {
                ranges.Add((start, end));
            }
        }

        var hunks = new List<ISpyDiffHunk>(ranges.Count);
        foreach (var range in ranges) {
            cancellationToken.ThrowIfCancellationRequested();
            var lines = new List<ISpyDiffLine>(range.End - range.Start);
            for (int index = range.Start; index < range.End; index++) {
                Edit edit = edits[index];
                lines.Add(new ISpyDiffLine {
                    Kind = edit.Kind, Text = edit.Text.ToString(),
                    ReferenceLine = edit.Kind == ISpyDiffLineKind.Added ? null : oldPositions[index] + 1,
                    DifferenceLine = edit.Kind == ISpyDiffLineKind.Removed ? null : newPositions[index] + 1
                });
            }
            int oldCount = oldPositions[range.End] - oldPositions[range.Start];
            int newCount = newPositions[range.End] - newPositions[range.Start];
            hunks.Add(new ISpyDiffHunk {
                ReferenceStart = oldPositions[range.Start] + (oldCount == 0 ? 0 : 1), ReferenceCount = oldCount,
                DifferenceStart = newPositions[range.Start] + (newCount == 0 ? 0 : 1), DifferenceCount = newCount,
                Lines = lines.AsReadOnly()
            });
        }
        return hunks.AsReadOnly();
    }

    private static string Render(string referenceLabel, string differenceLabel, IReadOnlyList<ISpyDiffHunk> hunks) {
        var text = new StringBuilder();
        text.Append("--- ").Append(referenceLabel).Append('\n');
        text.Append("+++ ").Append(differenceLabel).Append('\n');
        foreach (ISpyDiffHunk hunk in hunks) {
            text.AppendFormat(CultureInfo.InvariantCulture, "@@ -{0},{1} +{2},{3} @@\n",
                hunk.ReferenceStart, hunk.ReferenceCount, hunk.DifferenceStart, hunk.DifferenceCount);
            foreach (ISpyDiffLine line in hunk.Lines) {
                text.Append(line.Kind == ISpyDiffLineKind.Added ? '+' : line.Kind == ISpyDiffLineKind.Removed ? '-' : ' ');
                text.Append(line.Text).Append('\n');
            }
        }
        return text.ToString();
    }
}
