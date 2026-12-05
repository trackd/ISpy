namespace ISpy.Utilities;

internal static class SnapshotDiffer {
    private readonly record struct PathSegment(string? Name, int Index = -1, int BeforeIndex = -1,
        object? Before = null, object? After = null, bool IsRoot = false, bool IncludeTargets = false);

    public static IReadOnlyList<ISpyValueChange> Compare(ISpySnapshot? before, ISpySnapshot? after,
        CancellationToken cancellationToken, bool includeMembers = true, bool includeTargets = false) {
        var differences = new List<ISpyValueChange>();
        var path = new List<PathSegment> { new(null, Before: before, After: after, IsRoot: true, IncludeTargets: includeTargets) };
        // Compatibility analyzes member entries independently; avoid traversing their aggregate graph again.
        if (!includeMembers && before is ISpyTypeSnapshot left && after is ISpyTypeSnapshot right) {
            foreach (PropertyInfo property in ReflectionCache.GetPublicInstanceProperties(typeof(ISpyTypeSnapshot))) {
                if (property.Name == nameof(ISpyTypeSnapshot.Members)) continue;
                VisitChild(property.GetValue(left), property.GetValue(right), path, new PathSegment(property.Name),
                    true, differences, cancellationToken);
            }
        }
        else Visit(before, after, path, true, differences, cancellationToken);
        return differences.AsReadOnly();
    }

    private static void Visit(object? before, object? after, List<PathSegment> path, bool compareSource,
        List<ISpyValueChange> differences, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();
        if (ReferenceEquals(before, after))
            return;
        if (before is null || after is null) {
            Add(before, after, path, differences);
            return;
        }

        if (before is IDictionary leftMap && after is IDictionary rightMap) {
            var keys = new SortedSet<string>(leftMap.Keys.Cast<string>(), StringComparer.Ordinal);
            keys.UnionWith(rightMap.Keys.Cast<string>());
            foreach (string key in keys)
                VisitChild(leftMap.Contains(key) ? leftMap[key] : null, rightMap.Contains(key) ? rightMap[key] : null,
                    path, new PathSegment(key), compareSource, differences, cancellationToken);
            return;
        }

        if (before is IReadOnlyList<ISpyAttributeSnapshot> leftAttributes && after is IReadOnlyList<ISpyAttributeSnapshot> rightAttributes) {
            VisitUnordered(leftAttributes, rightAttributes, static attribute => (attribute.Type.ReflectionName, attribute.ConstructorIdentity,
                attribute.Type.FullName == "System.Reflection.AssemblyMetadataAttribute" && attribute.ConstructorArguments.Count > 0
                    ? attribute.ConstructorArguments[0].Value as string : null), path, compareSource, differences, cancellationToken);
            return;
        }
        if (before is IReadOnlyList<ISpyNamedAttributeArgument> leftArguments && after is IReadOnlyList<ISpyNamedAttributeArgument> rightArguments) {
            VisitUnordered(leftArguments, rightArguments, static argument => (argument.Kind, argument.Name),
                path, compareSource, differences, cancellationToken);
            return;
        }

        if (before is IEnumerable leftItems && after is IEnumerable rightItems && before is not string) {
            IEnumerator left = leftItems.GetEnumerator();
            IEnumerator right = rightItems.GetEnumerator();
            try {
                int index = 0;
                while (true) {
                    bool hasLeft = left.MoveNext();
                    bool hasRight = right.MoveNext();
                    if (!hasLeft && !hasRight)
                        break;
                    VisitChild(hasLeft ? left.Current : null, hasRight ? right.Current : null,
                        path, new PathSegment(null, index), compareSource, differences, cancellationToken);
                    index++;
                }
            }
            finally {
                (left as IDisposable)?.Dispose();
                (right as IDisposable)?.Dispose();
            }
            return;
        }

        Type type = before.GetType();
        if (type != after.GetType()) {
            Add(before, after, path, differences);
            return;
        }

        if (type.IsClass && type.Namespace == typeof(ISpySnapshot).Namespace) {
            foreach (PropertyInfo property in ReflectionCache.GetPublicInstanceProperties(type)) {
                if (!compareSource && property.Name == nameof(ISpySnapshot.Source))
                    continue;
                // A type's model shape changes with member contracts, not method bodies.
                bool includeSource = compareSource && property.Name != nameof(ISpyTypeSnapshot.Members);
                VisitChild(property.GetValue(before), property.GetValue(after), path, new PathSegment(property.Name),
                    includeSource, differences, cancellationToken);
            }
        }
        else if (!before.Equals(after)) {
            Add(before, after, path, differences);
        }
    }

    private static void VisitUnordered<T, TKey>(IReadOnlyList<T> before, IReadOnlyList<T> after, Func<T, TKey> key,
        List<PathSegment> path, bool compareSource, List<ISpyValueChange> differences, CancellationToken token) where TKey : notnull {
        if (before.Count == 0 || after.Count == 0) {
            for (int i = 0; i < before.Count; i++) VisitChild(before[i], null, path, new PathSegment(null, i), compareSource, differences, token);
            for (int i = 0; i < after.Count; i++) VisitChild(null, after[i], path, new PathSegment(null, i), compareSource, differences, token);
            return;
        }
        if (before.Count == 1 && after.Count == 1 && EqualityComparer<TKey>.Default.Equals(key(before[0]), key(after[0]))) {
            VisitChild(before[0], after[0], path, new PathSegment(null, 0), compareSource, differences, token);
            return;
        }
        var oldGroups = new Dictionary<TKey, List<int>>();
        var newGroups = new Dictionary<TKey, List<int>>();
        for (int i = 0; i < before.Count; i++) AddIndex(oldGroups, key(before[i]), i);
        for (int i = 0; i < after.Count; i++) AddIndex(newGroups, key(after[i]), i);
        var matches = new int[before.Count];
        for (int i = 0; i < matches.Length; i++) matches[i] = -1;
        var used = new bool[after.Count];
        foreach (var group in oldGroups) {
            token.ThrowIfCancellationRequested();
            if (!newGroups.TryGetValue(group.Key, out List<int>? candidates)) continue;
            if (group.Value.Count == 1 && candidates.Count == 1) {
                matches[group.Value[0]] = candidates[0];
                used[candidates[0]] = true;
                continue;
            }
            // Cancel exact repeated instances first; never zip ambiguous remaining attributes.
            foreach (int i in group.Value) {
                foreach (int j in candidates) {
                    if (!used[j] && Equivalent(before[i], after[j], token)) {
                        matches[i] = j;
                        used[j] = true;
                        break;
                    }
                }
            }
            int oldIndex = -1, newIndex = -1, oldCount = 0, newCount = 0;
            foreach (int i in group.Value) if (matches[i] < 0) { oldIndex = i; oldCount++; }
            foreach (int j in candidates) if (!used[j]) { newIndex = j; newCount++; }
            if (oldCount == 1 && newCount == 1) { matches[oldIndex] = newIndex; used[newIndex] = true; }
        }
        for (int i = 0; i < before.Count; i++) {
            int j = matches[i];
            VisitChild(before[i], j >= 0 ? after[j] : null, path,
                new PathSegment(null, j >= 0 ? j : i, j >= 0 ? i : -1), compareSource, differences, token);
        }
        for (int j = 0; j < after.Count; j++)
            if (!used[j]) VisitChild(null, after[j], path, new PathSegment(null, j), compareSource, differences, token);
    }

    private static void AddIndex<TKey>(Dictionary<TKey, List<int>> groups, TKey key, int index) where TKey : notnull {
        if (!groups.TryGetValue(key, out List<int>? values)) { values = []; groups.Add(key, values); }
        values.Add(index);
    }

    private static bool Equivalent(object? before, object? after, CancellationToken token) {
        token.ThrowIfCancellationRequested();
        if (ReferenceEquals(before, after)) return true;
        if (before is null || after is null) return false;
        if (before is IReadOnlyList<ISpyNamedAttributeArgument> leftNames && after is IReadOnlyList<ISpyNamedAttributeArgument> rightNames) {
            if (leftNames.Count != rightNames.Count) return false;
            foreach (var value in leftNames) {
                int leftCount = 0, rightCount = 0;
                foreach (var candidate in leftNames) if (Equivalent(value, candidate, token)) leftCount++;
                foreach (var candidate in rightNames) if (Equivalent(value, candidate, token)) rightCount++;
                if (leftCount != rightCount) return false;
            }
            return true;
        }
        if (before is IEnumerable left && after is IEnumerable right && before is not string) {
            IEnumerator a = left.GetEnumerator(), b = right.GetEnumerator();
            try {
                while (true) {
                    bool hasA = a.MoveNext(), hasB = b.MoveNext();
                    if (hasA != hasB) return false;
                    if (!hasA) return true;
                    if (!Equivalent(a.Current, b.Current, token)) return false;
                }
            }
            finally { (a as IDisposable)?.Dispose(); (b as IDisposable)?.Dispose(); }
        }
        Type type = before.GetType();
        if (type != after.GetType()) return false;
        if (!type.IsClass || type.Namespace != typeof(ISpySnapshot).Namespace) return before.Equals(after);
        foreach (PropertyInfo property in ReflectionCache.GetPublicInstanceProperties(type))
            if (!Equivalent(property.GetValue(before), property.GetValue(after), token)) return false;
        return true;
    }

    private static void VisitChild(object? before, object? after, List<PathSegment> path, PathSegment segment,
        bool compareSource, List<ISpyValueChange> differences, CancellationToken cancellationToken) {
        path.Add(segment with { Before = before, After = after });
        try {
            Visit(before, after, path, compareSource, differences, cancellationToken);
        }
        finally {
            path.RemoveAt(path.Count - 1);
        }
    }

    // Most visited values are unchanged. Materialize a pointer only for an emitted difference.
    private static string FormatPath(List<PathSegment> path, bool before = false) {
        if (path.Count == 1)
            return string.Empty;
        var text = new StringBuilder();
        foreach (PathSegment segment in path) {
            if (segment.IsRoot) continue;
            text.Append('/');
            if (segment.Name is null) {
                int index = before && segment.BeforeIndex >= 0 ? segment.BeforeIndex : segment.Index;
                text.Append(index.ToString(CultureInfo.InvariantCulture));
            }
            else {
                foreach (char character in segment.Name) {
                    if (character == '~') text.Append("~0");
                    else if (character == '/') text.Append("~1");
                    else text.Append(character);
                }
            }
        }
        return text.ToString();
    }

    private static void Add(object? before, object? after, List<PathSegment> path, List<ISpyValueChange> differences) {
        var context = new DifferenceContext();
        if (path[0].IncludeTargets)
            foreach (PathSegment segment in path)
                context.Visit(segment.After ?? segment.Before, segment.Name, segment.Index);
        ISpyChangeKind kind = before is null ? ISpyChangeKind.Added : after is null ? ISpyChangeKind.Removed : ISpyChangeKind.Modified;
        bool mapped = path.Any(segment => segment.BeforeIndex >= 0 && segment.BeforeIndex != segment.Index);
        ISpyValueChange change = mapped ? new ISpyMappedValueChange {
            BeforePath = before is null ? null : FormatPath(path, true),
            AfterPath = after is null ? null : FormatPath(path)
        } : new ISpyValueChange();
        differences.Add(change with {
            Path = FormatPath(path, after is null),
            ChangeKind = kind,
            Structured = path[0].IncludeTargets ? context.Create(kind, before, after) : null,
            Before = before,
            After = after
        });
    }
}
