namespace ISpy.Utilities;

internal static class AssemblyInput {
    public static StringComparer PathComparer { get; } = Path.DirectorySeparatorChar == '\\'
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private static readonly string[] PathProperties = ["AssemblyPath", "FilePath", "Path", "PSPath", "FullName"];

    internal static ErrorRecord? GetNameMismatch(string referenceName, string differencePath) {
        string? differenceName = AssemblyName.GetAssemblyName(differencePath).Name;
        if (string.Equals(referenceName, differenceName, StringComparison.OrdinalIgnoreCase))
            return null;
        return new ErrorRecord(new ArgumentException(
            $"Assembly names differ: reference '{referenceName}', difference '{differenceName}'. Use -AllowNameMismatch to compare different libraries."),
            "AssemblyNameMismatch", ErrorCategory.InvalidArgument, differencePath);
    }

    public static string GetPath(object? value) {
        PSObject? wrapper = value as PSObject;
        if (wrapper is not null)
            value = wrapper.BaseObject;

        string? path = value switch {
            string text => text,
            FileInfo file => file.FullName,
            Assembly assembly => assembly.Location,
            Type type => type.Assembly.Location,
            MemberInfo member => member.Module.Assembly.Location,
            System.Reflection.Module module => module.Assembly.Location,
            CmdletInfo cmdlet => cmdlet.ImplementingType.Assembly.Location,
            AliasInfo alias when alias.ResolvedCommand is not null => GetPath(alias.ResolvedCommand),
            PSModuleInfo module => module.Path,
            ISpyTypeInfo type => type.AssemblyPath,
            ISpyAssemblyInfo assembly => assembly.FilePath,
            ISpyDecompilationResult source => source.AssemblyPath,
            ISpyAssemblyChange change => change.After is null ? change.ReferencePath : change.DifferencePath,
            _ => null
        };

        // Preserve property-based pipelines, including Select-Object/PSCustomObject records.
        if (path is null && wrapper is not null) {
            foreach (string name in PathProperties) {
                object? candidate = wrapper.Properties[name]?.Value;
                if (candidate is PSObject propertyWrapper)
                    candidate = propertyWrapper.BaseObject;
                if (candidate is string text && !string.IsNullOrWhiteSpace(text)) {
                    path = text;
                    break;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Input must identify an assembly file: use a path, FileInfo, Assembly, Type, MemberInfo, binary cmdlet, module, or ISpy result.");

        return path!;
    }
}

/// <summary>Converts supported pipeline objects to an assembly path before string binding.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class AssemblyPathTransformationAttribute : ArgumentTransformationAttribute {
    public override object Transform(EngineIntrinsics engineIntrinsics, object inputData) {
        try {
            return AssemblyInput.GetPath(inputData);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException) {
            throw new ArgumentTransformationMetadataException(exception.Message, exception);
        }
    }
}
