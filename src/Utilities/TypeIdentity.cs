namespace ISpy.Utilities;

internal static class TypeIdentity {
    // Annotations affect source contracts, but defining assembly scopes are part of CLR type identity.
    public static bool Equals(ISpyTypeReference? left, ISpyTypeReference? right) {
        left = left?.RuntimeType ?? left;
        right = right?.RuntimeType ?? right;
        if (ReferenceEquals(left, right)) return true;
        if (left is null || right is null || !SameDefinition(left, right) || left.Assembly != right.Assembly
            || !Equals(left.ElementType, right.ElementType) || !SameTypes(left.GenericArguments, right.GenericArguments)
            || !SamePointer(left.FunctionPointer, right.FunctionPointer))
            return false;
        return true;
    }

    private static bool SameDefinition(ISpyTypeReference left, ISpyTypeReference right) {
        if (left.Kind != right.Kind || left.ArrayRank != right.ArrayRank) return false;
        if (left.ElementType is not null || left.FunctionPointer is not null) return true;
        if (left.GenericArguments.Count != 0 || right.GenericArguments.Count != 0)
            return left.DefinitionIdentity == right.DefinitionIdentity && left.FullName == right.FullName;
        return left.ReflectionName == right.ReflectionName;
    }

    private static bool SameTypes(IReadOnlyList<ISpyTypeReference> left, IReadOnlyList<ISpyTypeReference> right) {
        if (left.Count != right.Count) return false;
        for (int i = 0; i < left.Count; i++) if (!Equals(left[i], right[i])) return false;
        return true;
    }

    private static bool SamePointer(ISpyFunctionPointer? left, ISpyFunctionPointer? right) {
        if (ReferenceEquals(left, right)) return true;
        if (left is null || right is null || left.CallingConvention != right.CallingConvention
            || left.ReturnIsRefReadOnly != right.ReturnIsRefReadOnly || !Equals(left.ReturnType, right.ReturnType)
            || !SameTypes(left.ParameterTypes, right.ParameterTypes)
            || !SameTypes(left.CustomCallingConventions, right.CustomCallingConventions)
            || left.ParameterReferenceKinds.Count != right.ParameterReferenceKinds.Count) return false;
        for (int i = 0; i < left.ParameterReferenceKinds.Count; i++)
            if (left.ParameterReferenceKinds[i] != right.ParameterReferenceKinds[i]) return false;
        return true;
    }
}
