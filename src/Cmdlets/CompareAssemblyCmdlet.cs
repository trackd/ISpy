namespace ISpy.Cmdlets;

/// <summary>Compares decompiled declarations and assembly metadata without loading target assemblies for execution.</summary>
[Cmdlet(VerbsData.Compare, "Assembly")]
[OutputType(typeof(ISpyAssemblyChange))]
public sealed class CompareAssemblyCmdlet : PSCmdlet, IDisposable {
    private readonly CancellationTokenSource _cancellation = new();
    private SortedDictionary<string, ISpySnapshot>? _reference;
    private string? _referencePath;
    private string? _referenceName;

    [Parameter(Mandatory = true, Position = 0, HelpMessage = "Original assembly file or supported assembly object.")]
    [AssemblyPathTransformation]
    [ValidateNotNullOrEmpty]
    public string ReferencePath { get; set; } = string.Empty;

    [Parameter(Mandatory = true, Position = 1, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true,
        HelpMessage = "New assembly file or supported assembly object. Pipeline records are compared independently.")]
    [Alias("Path", "AssemblyPath", "FilePath", "FullName", "PSPath")]
    [AssemblyPathTransformation]
    [ValidateNotNullOrEmpty]
    public string DifferencePath { get; set; } = string.Empty;

    [Parameter(HelpMessage = "Include private and internal declarations as well as the public/protected API. Assembly metadata is always compared.")]
    public SwitchParameter IncludeAll { get; set; }

    [Parameter(HelpMessage = "Include decompiled source, method-body changes and unified source diffs in addition to structured metadata.")]
    public SwitchParameter IncludeSource { get; set; }

    [Parameter(HelpMessage = "Include exact snapshot paths and side-specific pointers in difference objects for diagnostic navigation.")]
    public SwitchParameter IncludeMetadata { get; set; }

    [Parameter(HelpMessage = "Allow comparison of assemblies with different simple assembly names.")]
    public SwitchParameter AllowNameMismatch { get; set; }

    protected override void ProcessRecord() {
        try {
            _referencePath ??= GetUnresolvedProviderPathFromPSPath(ReferencePath);
            string differencePath = GetUnresolvedProviderPathFromPSPath(DifferencePath);
            if (!AllowNameMismatch.IsPresent) {
                _referenceName ??= AssemblyName.GetAssemblyName(_referencePath).Name ?? string.Empty;
                if (AssemblyInput.GetNameMismatch(_referenceName, differencePath) is ErrorRecord error) {
                    WriteError(error);
                    return;
                }
            }
            bool publicOnly = !IncludeAll.IsPresent;
            _reference ??= AssemblyComparison.Read(_referencePath, publicOnly, IncludeSource.IsPresent, _cancellation.Token);
            SortedDictionary<string, ISpySnapshot> difference = AssemblyComparison.Read(differencePath, publicOnly,
                IncludeSource.IsPresent, _cancellation.Token);
            var identities = new SortedSet<string>(_reference.Keys, StringComparer.Ordinal);
            identities.UnionWith(difference.Keys);
            foreach (string identity in identities) {
                _cancellation.Token.ThrowIfCancellationRequested();
                _reference.TryGetValue(identity, out ISpySnapshot? before);
                difference.TryGetValue(identity, out ISpySnapshot? after);
                IReadOnlyList<ISpyValueChange> differences = SnapshotDiffer.Compare(before, after, _cancellation.Token, includeTargets: true);
                if (differences.Count == 0)
                    continue;

                var change = new ISpyAssemblyChange {
                    ChangeKind = before is null ? ISpyChangeKind.Added : after is null ? ISpyChangeKind.Removed : ISpyChangeKind.Modified,
                    EntityKind = (after ?? before)!.EntityKind,
                    Mode = IncludeSource.IsPresent ? ISpyComparisonMode.MetadataAndSource : ISpyComparisonMode.MetadataOnly,
                    PublicOnly = publicOnly,
                    HasMetadataChanges = differences.Any(change => change.Path != "/Source"),
                    HasSourceChanges = differences.Any(change => change.Path == "/Source")
                        || ((before is null || after is null) && (before?.Source is not null || after?.Source is not null)),
                    Identity = identity,
                    Before = before,
                    After = after,
                    Differences = DifferenceContext.Project(differences, IncludeMetadata.IsPresent),
                    SourceDiff = IncludeSource.IsPresent
                        ? UnifiedSourceDiff.Create(before?.Source, after?.Source, identity, _cancellation.Token) : null,
                    ReferencePath = _referencePath,
                    DifferencePath = differencePath
                };
                PSObject output = PSObject.AsPSObject(change);
                if (IncludeSource.IsPresent)
                    output.TypeNames.Insert(0, "ISpy.Models.ISpyAssemblyChange.WithSource");
                WriteObject(output);
            }
        }
        catch (PipelineStoppedException) {
            throw;
        }
        catch (OperationCanceledException) when (_cancellation.IsCancellationRequested) {
            throw new PipelineStoppedException();
        }
        catch (Exception exception) {
            WriteError(new ErrorRecord(exception, "AssemblyComparisonFailed", ErrorCategory.InvalidOperation, DifferencePath));
        }
    }

    protected override void StopProcessing() => _cancellation.Cancel();
    public void Dispose() => _cancellation.Dispose();
}
