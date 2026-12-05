namespace ISpy.Cmdlets;

/// <summary>Assesses public/protected assembly metadata using explicit compatibility rules.</summary>
[Cmdlet(VerbsDiagnostic.Test, "AssemblyCompatibility")]
[OutputType(typeof(ISpyCompatibilityReport))]
public sealed class TestAssemblyCompatibilityCmdlet : PSCmdlet, IDisposable {
    private readonly CancellationTokenSource _cancellation = new();
    private SortedDictionary<string, ISpySnapshot>? _reference;
    private string? _referencePath;
    private string? _referenceName;

    [Parameter(Mandatory = true, Position = 0, HelpMessage = "Original assembly file or supported assembly object.")]
    [AssemblyPathTransformation]
    [ValidateNotNullOrEmpty]
    public string ReferencePath { get; set; } = string.Empty;

    [Parameter(Mandatory = true, Position = 1, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true,
        HelpMessage = "Updated assembly file or supported assembly object. Produces one independent report per pipeline record.")]
    [Alias("Path", "AssemblyPath", "FilePath", "FullName", "PSPath")]
    [AssemblyPathTransformation]
    [ValidateNotNullOrEmpty]
    public string DifferencePath { get; set; } = string.Empty;

    [Parameter(HelpMessage = "Include full before/after snapshots, raw JSON Pointer evidence and candidate declarations under each finding's Metadata property.")]
    public SwitchParameter IncludeMetadata { get; set; }

    [Parameter(HelpMessage = "Include informational findings such as assembly version changes and ordinary declaration additions.")]
    public SwitchParameter IncludeInformation { get; set; }

    [Parameter(HelpMessage = "Allow comparison of assemblies with different simple assembly names.")]
    public SwitchParameter AllowNameMismatch { get; set; }

    protected override void ProcessRecord() {
        try {
            _referencePath ??= GetUnresolvedProviderPathFromPSPath(ReferencePath);
            string path = GetUnresolvedProviderPathFromPSPath(DifferencePath);
            if (!AllowNameMismatch.IsPresent) {
                _referenceName ??= AssemblyName.GetAssemblyName(_referencePath).Name ?? string.Empty;
                if (AssemblyInput.GetNameMismatch(_referenceName, path) is ErrorRecord error) {
                    WriteError(error);
                    return;
                }
            }
            _reference ??= AssemblyComparison.Read(_referencePath, true, false, _cancellation.Token);
            var updated = AssemblyComparison.Read(path, true, false, _cancellation.Token);
            using var stream = File.OpenRead(path);
            using var reader = new PEReader(stream);
            WriteObject(new ISpyCompatibilityReport {
                ReferencePath = _referencePath, DifferencePath = path,
                Findings = AssemblyCompatibility.Analyze(_reference, updated, _cancellation.Token,
                    reader.GetMetadataReader().ExportedTypes.Count != 0, IncludeMetadata.IsPresent, IncludeInformation.IsPresent)
            });
        }
        catch (PipelineStoppedException) { throw; }
        catch (OperationCanceledException) when (_cancellation.IsCancellationRequested) { throw new PipelineStoppedException(); }
        catch (Exception exception) {
            WriteError(new ErrorRecord(exception, "AssemblyCompatibilityFailed", ErrorCategory.InvalidOperation, DifferencePath));
        }
    }

    protected override void StopProcessing() => _cancellation.Cancel();
    public void Dispose() => _cancellation.Dispose();
}
