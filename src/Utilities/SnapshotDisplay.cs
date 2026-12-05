namespace ISpy.Utilities;

/// <summary>Compact display only. Typed contracts and JSON retain all snapshot metadata.</summary>
internal static class SnapshotDisplay {
    public static string Member(ISpyMemberSnapshot member) {
        var text = new StringBuilder();
        if (!member.IsConstructor) {
            AppendType(text, member.Type);
            text.Append(' ');
        }
        text.Append(member.Name);
        if (member.GenericParameters.Count > 0) {
            text.Append('<');
            for (int i = 0; i < member.GenericParameters.Count; i++) {
                if (i > 0) text.Append(", ");
                text.Append(member.GenericParameters[i].Name);
            }
            text.Append('>');
        }
        if (member.EntityKind == ISpyEntityKind.Method || member.IsIndexer) {
            text.Append(member.IsIndexer ? '[' : '(');
            for (int i = 0; i < member.Parameters.Count; i++) {
                if (i > 0) text.Append(", ");
                ISpyParameterSnapshot parameter = member.Parameters[i];
                text.Append(parameter.ReferenceKind switch {
                    ReferenceKind.Ref => "ref ", ReferenceKind.Out => "out ", ReferenceKind.In => "in ", _ => string.Empty
                });
                if (parameter.IsParams) text.Append("params ");
                AppendType(text, parameter.ReferenceKind != ReferenceKind.None && parameter.Type.ElementType is { } element
                    ? element : parameter.Type);
                text.Append(' ').Append(parameter.Name);
                if (parameter.HasDefaultValue) {
                    text.Append(" = ");
                    if (parameter.DefaultValue is null) text.Append("null");
                    else if (parameter.DefaultValue is string value) text.Append('"').Append(value).Append('"');
                    else if (parameter.DefaultValue is bool flag) text.Append(flag ? "true" : "false");
                    else text.Append(Convert.ToString(parameter.DefaultValue, CultureInfo.InvariantCulture));
                }
            }
            text.Append(member.IsIndexer ? ']' : ')');
        }
        return text.ToString();
    }

    public static string TypeName(ISpyTypeReference type) {
        var text = new StringBuilder();
        AppendType(text, type);
        return text.ToString();
    }

    private static void AppendType(StringBuilder text, ISpyTypeReference type) {
        if (type.ElementType is not null) {
            AppendType(text, type.ElementType);
            if (type.ArrayRank is int rank) {
                text.Append('[').Append(',', Math.Max(0, rank - 1)).Append(']');
                if (type.Nullability == Nullability.Nullable) text.Append('?');
            }
            else if (type.ReflectionName.Length > 0 && type.ReflectionName[^1] is '*' or '&') text.Append(type.ReflectionName[^1]);
            return;
        }
        string? alias = type.FullName switch {
            "System.Void" => "void", "System.Boolean" => "bool", "System.Byte" => "byte",
            "System.SByte" => "sbyte", "System.Int16" => "short", "System.UInt16" => "ushort",
            "System.Int32" => "int", "System.UInt32" => "uint", "System.Int64" => "long",
            "System.UInt64" => "ulong", "System.Single" => "float", "System.Double" => "double",
            "System.Decimal" => "decimal", "System.Char" => "char", "System.String" => "string",
            "System.Object" => "object", _ => null
        };
        if (type.FunctionPointer is not null || type.TupleElements.Count > 0) {
            text.Append(type.ReflectionName);
            return;
        }
        string name = alias ?? (type.Name.Length == 0 ? type.ReflectionName : type.Name);
        int arity = name.IndexOf('`');
        text.Append(name, 0, arity >= 0 ? arity : name.Length);
        if (type.GenericArguments.Count > 0) {
            text.Append('<');
            for (int i = 0; i < type.GenericArguments.Count; i++) {
                if (i > 0) text.Append(", ");
                AppendType(text, type.GenericArguments[i]);
            }
            text.Append('>');
        }
        if (type.Nullability == Nullability.Nullable && type.IsReferenceType == true) text.Append('?');
    }
}
