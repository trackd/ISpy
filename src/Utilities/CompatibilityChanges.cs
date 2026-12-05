namespace ISpy.Utilities;

internal static class CompatibilityChanges {
    public static IReadOnlyList<ISpyCompatibilityChange> Create(ISpySnapshot? before, ISpySnapshot? after,
        IReadOnlyList<ISpyValueChange> evidence, IReadOnlyList<ISpyMemberSnapshot> candidates) {
        var changes = new List<ISpyCompatibilityChange>(evidence.Count + (candidates.Count == 0 ? 0 : 1));
        bool typeChanged = false;
        foreach (ISpyValueChange change in evidence) {
            if (change.Path.StartsWith("/Type/", StringComparison.Ordinal) && before is ISpyMemberSnapshot oldMember
                && after is ISpyMemberSnapshot newMember && oldMember.Type.ReflectionName != newMember.Type.ReflectionName) {
                if (!typeChanged) changes.Add(new ISpyCompatibilityChange {
                    Subject = oldMember.EntityKind == ISpyEntityKind.Method ? "Return type" : "Value type",
                    Before = oldMember.Type.ReflectionName, After = newMember.Type.ReflectionName
                });
                typeChanged = true;
                continue;
            }
            changes.Add(new ISpyCompatibilityChange {
                Subject = (change.Before ?? change.After) is ISpyAttributeSnapshot attribute ? AttributeName(attribute)
                    : Subject(change.Before is null ? after : before, after,
                        change is ISpyMappedValueChange mapped
                            ? (change.Before is null ? mapped.AfterPath : mapped.BeforePath) ?? change.Path : change.Path),
                Before = Value(change.Before), After = Value(change.After)
            });
        }
        if (candidates.Count != 0)
            changes.Add(new ISpyCompatibilityChange { Subject = "Available signatures", After = candidates.Select(candidate => candidate.ToString()).ToArray() });
        return changes.AsReadOnly();
    }

    private static object? Value(object? value) => value switch {
        ISpySnapshot snapshot => snapshot.ToString(),
        ISpyTypeReference type => type.ReflectionName,
        ISpyAttributeSnapshot attribute when attribute.Type.FullName == "System.Reflection.AssemblyMetadataAttribute"
            && attribute.ConstructorArguments.Count > 1 => Value(attribute.ConstructorArguments[1].Value),
        ISpyAttributeSnapshot attribute => "[" + attribute.Type.Name + "]",
        ISpyAttributeArgument argument => Value(argument.Value),
        ISpyNamedAttributeArgument argument => Value(argument.Value),
        _ => value
    };

    private static string AttributeName(ISpyAttributeSnapshot attribute)
        => attribute.Type.FullName == "System.Reflection.AssemblyMetadataAttribute" && attribute.ConstructorArguments.Count > 0
            && attribute.ConstructorArguments[0].Value is string key ? attribute.Type.Name + "[" + key + "]" : attribute.Type.Name;

    private static string Subject(ISpySnapshot? before, ISpySnapshot? after, string path) {
        if (path.Length == 0) return (after ?? before)!.EntityKind.ToString();
        const string parameterPrefix = "/Parameters/";
        const string attributePrefix = "/Attributes/";
        const string returnAttributePrefix = "/ReturnTypeAttributes/";
        const string moduleAttributePrefix = "/ModuleAttributes/";
        bool isParameter = path.StartsWith(parameterPrefix, StringComparison.Ordinal);
        int prefix = isParameter ? parameterPrefix.Length
            : path.StartsWith(attributePrefix, StringComparison.Ordinal) ? attributePrefix.Length
            : path.StartsWith(returnAttributePrefix, StringComparison.Ordinal) ? returnAttributePrefix.Length
            : path.StartsWith(moduleAttributePrefix, StringComparison.Ordinal) ? moduleAttributePrefix.Length : 0;
        if (prefix != 0) {
            ReadOnlySpan<char> remaining = path.AsSpan(prefix);
            int slash = remaining.IndexOf('/');
            ReadOnlySpan<char> indexText = slash < 0 ? remaining : remaining[..slash];
            int index = 0;
            bool valid = !indexText.IsEmpty;
            foreach (char character in indexText) {
                if (character < '0' || character > '9' || index > (int.MaxValue - 9) / 10) { valid = false; break; }
                index = index * 10 + character - '0';
            }
            if (valid) {
                string? name = null;
                ISpyAttributeSnapshot? attribute = null;
                if (isParameter && (before ?? after) is ISpyMemberSnapshot member && index < member.Parameters.Count)
                    name = "Parameter " + member.Parameters[index].Name;
                else if (!isParameter) {
                    IReadOnlyList<ISpyAttributeSnapshot>? attributes = (before ?? after) switch {
                        ISpyMemberSnapshot returnMember when prefix == returnAttributePrefix.Length => returnMember.ReturnTypeAttributes,
                        ISpyDeclarationSnapshot declaration => declaration.Attributes,
                        ISpyAssemblySnapshot assembly when prefix == moduleAttributePrefix.Length => assembly.ModuleAttributes,
                        ISpyAssemblySnapshot assembly => assembly.Attributes, _ => null
                    };
                    if (attributes is not null && index < attributes.Count) { attribute = attributes[index]; name = AttributeName(attribute); }
                }
                if (name is not null) {
                    var text = new StringBuilder(name);
                    const string namedPrefix = "/NamedArguments/";
                    int suffix = prefix + slash;
                    if (attribute?.Type.FullName == "System.Reflection.AssemblyMetadataAttribute" && slash >= 0
                        && path.AsSpan(suffix).SequenceEqual("/ConstructorArguments/1/Value".AsSpan())) return name + ".Value";
                    if (attribute is not null && slash >= 0 && path.AsSpan(suffix).StartsWith(namedPrefix.AsSpan(), StringComparison.Ordinal)) {
                        int start = suffix + namedPrefix.Length, end = start;
                        int argumentIndex = 0;
                        while (end < path.Length && path[end] >= '0' && path[end] <= '9') { argumentIndex = checked(argumentIndex * 10 + path[end] - '0'); end++; }
                        if (end > start && argumentIndex < attribute.NamedArguments.Count) {
                            text.Append('.').Append(attribute.NamedArguments[argumentIndex].Name);
                            if (!path.AsSpan(end).SequenceEqual("/Value".AsSpan())) text.Append(path, end, path.Length - end).Replace('/', '.');
                            return text.ToString();
                        }
                    }
                    if (slash >= 0) text.Append(path, prefix + slash, path.Length - prefix - slash).Replace('/', '.');
                    return text.ToString();
                }
            }
        }
        var subject = new StringBuilder(path.Length);
        subject.Append(path, 1, path.Length - 1).Replace('/', '.');
        return subject.ToString();
    }
}
