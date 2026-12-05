namespace ISpy.Utilities;

internal static class SignatureChanges {
    internal readonly record struct Result(IReadOnlyList<ISpyCompatibilityChange> Changes, string Message);

    public static Result Create(ISpyMemberSnapshot before, ISpyMemberSnapshot after, CancellationToken token) {
        var changes = new List<ISpyCompatibilityChange> {
            new() { Subject = "Signature", Before = before.ToString(), After = after.ToString() }
        };
        var matches = new int[before.Parameters.Count];
        for (int i = 0; i < matches.Length; i++) matches[i] = -1;
        var used = new bool[after.Parameters.Count];
        for (int i = 0; i < before.Parameters.Count; i++) {
            string name = before.Parameters[i].Name;
            if (name.Length == 0 || before.Parameters.Count(parameter => parameter.Name == name) != 1) continue;
            int match = -1, count = 0;
            for (int j = 0; j < after.Parameters.Count; j++) if (after.Parameters[j].Name == name) { match = j; count++; }
            if (count == 1) { matches[i] = match; used[match] = true; }
        }
        int oldIndex = -1, newIndex = -1, oldCount = 0, newCount = 0;
        for (int i = 0; i < matches.Length; i++) if (matches[i] < 0) { oldIndex = i; oldCount++; }
        for (int j = 0; j < used.Length; j++) if (!used[j]) { newIndex = j; newCount++; }
        if (oldCount == 1 && newCount == 1) { matches[oldIndex] = newIndex; used[newIndex] = true; }
        if (before.GenericParameters.Count != after.GenericParameters.Count)
            Add(changes, "Generic arity", before.GenericParameters.Count, after.GenericParameters.Count);
        for (int i = 0; i < before.Parameters.Count; i++) {
            token.ThrowIfCancellationRequested();
            ISpyParameterSnapshot old = before.Parameters[i];
            if (matches[i] < 0) { Parameter(changes, old, false); continue; }
            ISpyParameterSnapshot current = after.Parameters[matches[i]];
            string prefix = "Parameter " + old.Name + ".";
            Add(changes, prefix + "Type", old.Type.ReflectionName, current.Type.ReflectionName);
            if (old.Type.ReflectionName == current.Type.ReflectionName && !TypeIdentity.Equals(old.Type, current.Type))
                Add(changes, prefix + "Type identity", old.Type, current.Type);
            Add(changes, prefix + "Nullability", old.Type.Nullability, current.Type.Nullability);
            Add(changes, prefix + "Lifetime", old.Lifetime, current.Lifetime);
            Add(changes, prefix + "Name", old.Name, current.Name);
            Add(changes, prefix + "Position", old.Position, current.Position);
            Add(changes, prefix + "IsOptional", old.IsOptional, current.IsOptional);
            Add(changes, prefix + "ReferenceKind", old.ReferenceKind, current.ReferenceKind);
            Add(changes, prefix + "IsParams", old.IsParams, current.IsParams);
            Add(changes, prefix + "HasDefaultValue", old.HasDefaultValue, current.HasDefaultValue);
            Add(changes, prefix + "DefaultValue", old.DefaultValue, current.DefaultValue);
            if (old.Attributes.Count != 0 || current.Attributes.Count != 0) {
                var left = new ISpyAssemblySnapshot { Attributes = old.Attributes };
                var right = new ISpyAssemblySnapshot { Attributes = current.Attributes };
                foreach (var change in CompatibilityChanges.Create(left, right, SnapshotDiffer.Compare(left, right, token), []))
                    changes.Add(change with { Subject = prefix + change.Subject });
            }
        }
        int required = 0;
        string? requiredName = null;
        for (int j = 0; j < after.Parameters.Count; j++) {
            if (used[j]) continue;
            ISpyParameterSnapshot parameter = after.Parameters[j];
            Parameter(changes, parameter, true);
            if (!parameter.IsOptional) { required++; requiredName = parameter.Name; }
        }
        string message = required == 1 ? $"Signature changed: required parameter '{requiredName}' added."
            : required > 1 ? $"Signature changed: {required} required parameters added." : "Signature changed.";
        return new Result(changes.AsReadOnly(), message);
    }

    private static void Parameter(List<ISpyCompatibilityChange> changes, ISpyParameterSnapshot parameter, bool added) {
        string prefix = "Parameter " + parameter.Name + ".";
        Put(changes, prefix + "Type", parameter.Type.ReflectionName, added);
        Put(changes, prefix + "Position", parameter.Position, added);
        Put(changes, prefix + "IsOptional", parameter.IsOptional, added);
        if (parameter.ReferenceKind != ReferenceKind.None) Put(changes, prefix + "ReferenceKind", parameter.ReferenceKind, added);
        if (parameter.IsParams) Put(changes, prefix + "IsParams", true, added);
        if (parameter.HasDefaultValue) {
            Put(changes, prefix + "HasDefaultValue", true, added);
            Put(changes, prefix + "DefaultValue", parameter.DefaultValue, added);
        }
    }
    private static void Put(List<ISpyCompatibilityChange> changes, string subject, object? value, bool added)
        => changes.Add(new ISpyCompatibilityChange { Subject = subject, Before = added ? null : value, After = added ? value : null });
    private static void Add(List<ISpyCompatibilityChange> changes, string subject, object? before, object? after) {
        if (!Equals(before, after)) changes.Add(new ISpyCompatibilityChange { Subject = subject, Before = before, After = after });
    }
}
