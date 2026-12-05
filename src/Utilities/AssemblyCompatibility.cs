namespace ISpy.Utilities;

/// <summary>Conservative rules over the same detached contracts used by Compare-Assembly.</summary>
internal static class AssemblyCompatibility {
    private const ISpyCompatibilityImpact Api = ISpyCompatibilityImpact.Binary | ISpyCompatibilityImpact.Source;

    public static IReadOnlyList<ISpyCompatibilityFinding> Analyze(
        SortedDictionary<string, ISpySnapshot> before, SortedDictionary<string, ISpySnapshot> after,
        CancellationToken cancellationToken, bool hasExportedTypes = false, bool includeMetadata = false, bool includeInformation = false) {
        var findings = new List<ISpyCompatibilityFinding>();
        var oldMembers = before.Values.OfType<ISpyMemberSnapshot>().ToLookup(MemberKey);
        var newMembers = after.Values.OfType<ISpyMemberSnapshot>().ToLookup(MemberKey);
        var paired = new Dictionary<string, ISpyMemberSnapshot>(StringComparer.Ordinal);
        var pairedTargets = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in oldMembers) {
            ISpyMemberSnapshot[] removed = group.Where(member => !after.ContainsKey(member.Identity)).Take(2).ToArray();
            ISpyMemberSnapshot[] added = newMembers[group.Key].Where(member => !before.ContainsKey(member.Identity)).Take(2).ToArray();
            if (removed.Length == 1 && added.Length == 1) {
                paired.Add(removed[0].Identity, added[0]);
                pairedTargets.Add(added[0].Identity);
            }
        }
        var identities = new SortedSet<string>(before.Keys, StringComparer.Ordinal);
        identities.UnionWith(after.Keys);
        foreach (string identity in identities) {
            cancellationToken.ThrowIfCancellationRequested();
            if (pairedTargets.Contains(identity)) continue;
            before.TryGetValue(identity, out ISpySnapshot? old);
            after.TryGetValue(identity, out ISpySnapshot? current);
            // Members of a removed/added type are covered by that type's finding.
            if ((old ?? current) is ISpyMemberSnapshot member && member.DeclaringType?.DefinitionIdentity is string parent
                && (!before.ContainsKey(parent) || !after.ContainsKey(parent)))
                continue;

            bool signatureChanged = false;
            if (current is null && paired.TryGetValue(identity, out ISpyMemberSnapshot? replacement)) {
                current = replacement;
                signatureChanged = true;
            }

            ISpySnapshot? analysisBefore = ForAnalysis(old), analysisAfter = ForAnalysis(current);
            IReadOnlyList<ISpyValueChange> differences = SnapshotDiffer.Compare(analysisBefore, analysisAfter, cancellationToken, includeMembers: false);
            if (differences.Count == 0) continue;
            var rules = new Rules(analysisBefore, analysisAfter, differences, findings, includeMetadata, includeInformation);
            if (signatureChanged && old is ISpyMemberSnapshot previous && current is ISpyMemberSnapshot updated) {
                bool uncertain = hasExportedTypes;
                if (previous.DeclaringType?.DefinitionIdentity is string ownerIdentity && after.TryGetValue(ownerIdentity, out var owner)
                    && owner is ISpyTypeSnapshot type) uncertain |= type.BaseTypes.Any(IsNontrivialBase);
                var signature = SignatureChanges.Create(previous, updated, cancellationToken);
                // Even an appended optional parameter breaks existing method-group/delegate conversions.
                rules.AddSignature(uncertain ? ISpyCompatibilitySeverity.Review : ISpyCompatibilitySeverity.Breaking,
                    Api,
                    uncertain ? signature.Message + " Check inherited lookup or forwarding." : signature.Message, signature.Changes);
            }
            if (old is null) {
                AnalyzeAddition(rules, current!, oldMembers, after);
                continue;
            }
            if (current is null) {
                bool uncertain = hasExportedTypes;
                ReadOnlyCollection<ISpyMemberSnapshot> candidates = Array.AsReadOnly(Array.Empty<ISpyMemberSnapshot>());
                if (old is ISpyMemberSnapshot removed) {
                    candidates = Array.AsReadOnly(newMembers[MemberKey(removed)].ToArray());
                    if (removed.DeclaringType?.DefinitionIdentity is string declaring && after.TryGetValue(declaring, out var owner)
                        && owner is ISpyTypeSnapshot type)
                        uncertain |= type.BaseTypes.Any(IsNontrivialBase);
                }
                rules.AddWithCandidates(old is ISpyDeclarationSnapshot ? "DeclarationRemoved"
                        : old is ISpyReferenceSnapshot ? "ReferenceRemoved" : "MetadataRemoved",
                    old is ISpyReferenceSnapshot ? ISpyCompatibilitySeverity.Information
                        : old is ISpyDeclarationSnapshot && !uncertain ? ISpyCompatibilitySeverity.Breaking : ISpyCompatibilitySeverity.Review,
                    Api,
                    uncertain ? "Declaration disappeared; check forwarding or inherited lookup before treating it as removed."
                        : candidates.Count > 0 ? "A previous signature was removed; inspect the available signatures."
                        : $"{old.EntityKind} removed: {old.Identity}", candidates);
                continue;
            }

            if (old is ISpyDeclarationSnapshot left && current is ISpyDeclarationSnapshot right) {
                if ((Access(left.Accessibility) & ~Access(right.Accessibility)) != 0)
                    rules.Add("AccessibilityReduced", ISpyCompatibilitySeverity.Breaking, Api, "Previously available access was removed.", "/Accessibility");
                if (left.IsStatic != right.IsStatic)
                    rules.Add("StaticContractChanged", ISpyCompatibilitySeverity.Breaking, Api, "Static/instance contract changed.", "/IsStatic");
                if (!left.IsAbstract && right.IsAbstract)
                    rules.Add("AbstractContractAdded", ISpyCompatibilitySeverity.Breaking, Api, "An existing declaration now requires an implementation.", "/IsAbstract");
                if (!left.IsSealed && right.IsSealed)
                    rules.Add("DeclarationSealed", ISpyCompatibilitySeverity.Breaking, Api, "Existing inheritance or overrides can no longer be used.", "/IsSealed");
            }
            if (old is ISpyTypeSnapshot oldType && current is ISpyTypeSnapshot newType) {
                if (oldType.Kind != newType.Kind)
                    rules.Add("TypeKindChanged", ISpyCompatibilitySeverity.Breaking, Api, "The kind of type changed.", "/Kind");
                if (oldType.IsByRefLike != newType.IsByRefLike)
                    rules.Add("ByRefLikeChanged", ISpyCompatibilitySeverity.Breaking, Api, "The type's ref-like restrictions changed.", "/IsByRefLike");
                rules.IfChanged("BaseContractChanged", ISpyCompatibilitySeverity.Review, Api, "Base class or interfaces changed; inherited and implementation contracts need review.", "/BaseTypes");
                rules.IfChanged("EnumUnderlyingTypeChanged", ISpyCompatibilitySeverity.Breaking, Api, "Enum storage type changed.", "/EnumUnderlyingType");
                // Nested types have independent entries, so avoid duplicate findings.
                rules.Ignore("/NestedTypes");
            }
            if (old is ISpyMemberSnapshot oldMember && current is ISpyMemberSnapshot newMember)
                AnalyzeMember(rules, oldMember, newMember);
            if (old is ISpyAssemblySnapshot && current is ISpyAssemblySnapshot && old.EntityKind == ISpyEntityKind.Assembly) {
                rules.IfChanged("AssemblyIdentityChanged", ISpyCompatibilitySeverity.Breaking, Api,
                    "Assembly name, culture or public key token changed.", "/Name", "/FullName", "/Culture", "/PublicKeyToken");
                rules.IfChanged("AssemblyVersionChanged", ISpyCompatibilitySeverity.Information, ISpyCompatibilityImpact.Binary,
                    "Assembly version changed; runtime binding policy is outside this assessment.", "/Version");
            }
            rules.IfChanged("GenericContractChanged", ISpyCompatibilitySeverity.Review, Api,
                "Generic constraints, variance or parameter metadata changed.", "/GenericParameters");
            rules.IfChanged("AttributeContractChanged", ISpyCompatibilitySeverity.Review,
                ISpyCompatibilityImpact.Source | ISpyCompatibilityImpact.Behavior | ISpyCompatibilityImpact.Serialization,
                "Attributes changed; inspect required-member, binding, validation and serialization contracts.", "/Attributes", "/ReturnTypeAttributes");
            rules.Remaining();
        }
        return findings.AsReadOnly();
    }

    private static bool IsNontrivialBase(ISpyTypeReference type)
        => type.FullName is not ("System.Object" or "System.ValueType" or "System.Enum");

    private static ISpySnapshot? ForAnalysis(ISpySnapshot? snapshot) => snapshot is ISpyAssemblySnapshot assembly
        && assembly.EntityKind == ISpyEntityKind.AssemblyAttributes
        ? assembly with { Attributes = Array.AsReadOnly(assembly.Attributes.Where(attribute => attribute.Type.FullName is not
            ("System.Reflection.AssemblyFileVersionAttribute" or "System.Reflection.AssemblyInformationalVersionAttribute"
             or "System.Reflection.AssemblyVersionAttribute")).ToArray()) } : snapshot;

    private static (string? DeclaringType, string Name, ISpyEntityKind Kind) MemberKey(ISpyMemberSnapshot member)
        => (member.DeclaringType?.DefinitionIdentity, member.Name, member.EntityKind);

    // Audiences: unrelated external caller, external derived caller, same-assembly caller.
    private static int Access(Accessibility accessibility) => accessibility switch {
        Accessibility.Public => 7, Accessibility.ProtectedOrInternal => 6,
        Accessibility.Protected => 2, Accessibility.Internal => 4,
        Accessibility.ProtectedAndInternal => 0, _ => 0
    };

    private static void AnalyzeAddition(Rules rules, ISpySnapshot added,
        ILookup<(string? DeclaringType, string Name, ISpyEntityKind Kind), ISpyMemberSnapshot> oldMembers,
        SortedDictionary<string, ISpySnapshot> updated) {
        if (added is ISpyMemberSnapshot member) {
            if (member.IsAbstract)
                rules.Add("AbstractMemberAdded", ISpyCompatibilitySeverity.Breaking, Api,
                    "Existing implementations or derived types must implement the new abstract member.");
            else if (member.Attributes.Any(attribute => attribute.Type.FullName == "System.Runtime.CompilerServices.RequiredMemberAttribute"))
                rules.Add("RequiredMemberAdded", ISpyCompatibilitySeverity.Review, ISpyCompatibilityImpact.Source,
                    "A required model member was added; inspect constructors and object initializers.");
            else if (member.EntityKind is ISpyEntityKind.Property or ISpyEntityKind.Field)
                rules.Add("ModelShapeChanged", ISpyCompatibilitySeverity.Review, ISpyCompatibilityImpact.Serialization | ISpyCompatibilityImpact.Source,
                    "A public field or property was added; serialization/output shape depends on consumer configuration.");
            else if (oldMembers[MemberKey(member)].Any(old => updated.ContainsKey(old.Identity)))
                rules.Add("OverloadAdded", ISpyCompatibilitySeverity.Review, ISpyCompatibilityImpact.Source,
                    "A new overload coexists with a previous signature; overload resolution can change on recompilation.");
            else
                rules.Add("DeclarationAdded", ISpyCompatibilitySeverity.Information, ISpyCompatibilityImpact.None, "A declaration was added.");
        }
        else
            rules.Add("DeclarationAdded", ISpyCompatibilitySeverity.Information, ISpyCompatibilityImpact.None, "A declaration or metadata entry was added.");
    }

    private static void AnalyzeMember(Rules rules, ISpyMemberSnapshot old, ISpyMemberSnapshot current) {
        if (!TypeIdentity.Equals(old.Type, current.Type) || rules.HasChanged("/ReturnTypeIsRefReadOnly"))
            rules.Add("ReturnOrValueTypeChanged", ISpyCompatibilitySeverity.Breaking, Api,
                "Declared return/output or value type changed.", "/Type", "/ReturnTypeIsRefReadOnly");
        if (old.IsVirtual && !current.IsVirtual)
            rules.Add("VirtualContractRemoved", ISpyCompatibilitySeverity.Breaking, Api, "Existing overrides are no longer supported.", "/IsVirtual");
        if (!old.IsReadOnly && current.IsReadOnly)
            rules.Add("FieldBecameReadOnly", ISpyCompatibilitySeverity.Breaking, ISpyCompatibilityImpact.Source, "A previously writable field became readonly.", "/IsReadOnly");
        rules.IfChanged("ConstantContractChanged", ISpyCompatibilitySeverity.Review, ISpyCompatibilityImpact.Source | ISpyCompatibilityImpact.Behavior,
            "A constant or its value changed; compiled consumers may retain the old value.", "/IsConst", "/ConstantValue");
        if (old.IsExtensionMethod && !current.IsExtensionMethod)
            rules.Add("ExtensionSyntaxRemoved", ISpyCompatibilitySeverity.Breaking, ISpyCompatibilityImpact.Source, "Extension-call syntax is no longer available.", "/IsExtensionMethod");
        for (int i = 0; i < Math.Min(old.Parameters.Count, current.Parameters.Count); i++) {
            ISpyParameterSnapshot left = old.Parameters[i], right = current.Parameters[i];
            string path = "/Parameters/" + i.ToString(CultureInfo.InvariantCulture);
            if (!TypeIdentity.Equals(left.Type, right.Type))
                rules.Add("ParameterTypeChanged", ISpyCompatibilitySeverity.Breaking, Api,
                    "The parameter's type identity or defining assembly changed.", path + "/Type");
            rules.IfChanged("ParameterAnnotationChanged", ISpyCompatibilitySeverity.Review,
                ISpyCompatibilityImpact.Source | ISpyCompatibilityImpact.Behavior,
                "Parameter source annotations changed while its CLR type identity is preserved.", path + "/Type");
            if (left.IsOptional && !right.IsOptional)
                rules.Add("ParameterBecameRequired", ISpyCompatibilitySeverity.Breaking, ISpyCompatibilityImpact.Source,
                    "A previously optional parameter must now be supplied.", path + "/IsOptional", path + "/HasDefaultValue", path + "/DefaultValue");
            if (left.Name != right.Name)
                rules.Add("ParameterRenamed", ISpyCompatibilitySeverity.Breaking, ISpyCompatibilityImpact.Source,
                    "Named-argument callers must use the new parameter name.", path + "/Name");
            if (left.ReferenceKind != right.ReferenceKind)
                rules.Add("ParameterReferenceKindChanged", ISpyCompatibilitySeverity.Breaking, ISpyCompatibilityImpact.Source,
                    "The parameter's ref/out/in contract changed.", path + "/ReferenceKind");
            if (left.IsParams && !right.IsParams)
                rules.Add("ParamsRemoved", ISpyCompatibilitySeverity.Breaking, ISpyCompatibilityImpact.Source,
                    "Expanded params arguments are no longer accepted.", path + "/IsParams");
            rules.IfChanged("ParameterDefaultChanged", ISpyCompatibilitySeverity.Review, ISpyCompatibilityImpact.Behavior,
                "An optional/default-value contract changed; recompilation can change behavior.", path + "/DefaultValue", path + "/HasDefaultValue", path + "/IsOptional");
        }
        foreach (ISpyMemberSnapshot accessor in old.Accessors) {
            ISpyMemberSnapshot? replacement = current.Accessors.FirstOrDefault(item => item.AccessorKind == accessor.AccessorKind);
            if (replacement is null || (Access(accessor.Accessibility) & ~Access(replacement.Accessibility)) != 0)
                rules.Add("AccessorRemovedOrRestricted", ISpyCompatibilitySeverity.Breaking, Api,
                    "A previously accessible property/event accessor is missing or restricted.", "/Accessors");
            else if (!accessor.IsInitOnly && replacement.IsInitOnly)
                rules.Add("SetterBecameInitOnly", ISpyCompatibilitySeverity.Breaking, Api,
                    "A normal setter now permits initialization only.", "/Accessors");
        }
        foreach (ISpyMemberSnapshot accessor in current.Accessors) {
            if (accessor.IsAbstract && !old.Accessors.Any(item => item.AccessorKind == accessor.AccessorKind))
                rules.Add("AbstractAccessorAdded", ISpyCompatibilitySeverity.Breaking, Api,
                    "Existing implementations or derived types must implement the new abstract accessor.", "/Accessors");
        }
        rules.IfChanged("OutputShapeMetadataChanged", ISpyCompatibilitySeverity.Review,
            ISpyCompatibilityImpact.Source | ISpyCompatibilityImpact.Serialization,
            "Output type annotations, tuple names or nested type metadata changed.", "/Type");
    }

    private sealed class Rules(ISpySnapshot? before, ISpySnapshot? after, IReadOnlyList<ISpyValueChange> differences,
        List<ISpyCompatibilityFinding> findings, bool includeMetadata, bool includeInformation) {
        private readonly HashSet<ISpyValueChange> _handled = new();
        private static bool Matches(string path, string prefix) => path == prefix || path.StartsWith(prefix + "/", StringComparison.Ordinal);
        public void Ignore(params string[] prefixes) {
            foreach (var difference in differences)
                if (prefixes.Any(prefix => Matches(difference.Path, prefix))) _handled.Add(difference);
        }
        public void IfChanged(string rule, ISpyCompatibilitySeverity severity, ISpyCompatibilityImpact impact,
            string message, params string[] prefixes) {
            if (HasChanged(prefixes))
                Add(rule, severity, impact, message, prefixes);
        }
        public bool HasChanged(params string[] prefixes)
            => differences.Any(difference => !_handled.Contains(difference) && prefixes.Any(prefix => Matches(difference.Path, prefix)));
        public void Add(string rule, ISpyCompatibilitySeverity severity, ISpyCompatibilityImpact impact, string message,
            params string[] prefixes) => AddCore(rule, severity, impact, message, prefixes, []);
        public void AddWithCandidates(string rule, ISpyCompatibilitySeverity severity, ISpyCompatibilityImpact impact,
            string message, IReadOnlyList<ISpyMemberSnapshot> candidates) => AddCore(rule, severity, impact, message, [], candidates);
        public void AddSignature(ISpyCompatibilitySeverity severity, ISpyCompatibilityImpact impact, string message,
            IReadOnlyList<ISpyCompatibilityChange> changes)
            => AddCore("SignatureChanged", severity, impact, message, ["/Identity", "/FullName", "/Parameters"], [], changes);
        private void AddCore(string rule, ISpyCompatibilitySeverity severity, ISpyCompatibilityImpact impact, string message,
            string[] prefixes, IReadOnlyList<ISpyMemberSnapshot> candidates, IReadOnlyList<ISpyCompatibilityChange>? changes = null) {
            var evidence = differences.Where(difference => !_handled.Contains(difference)
                && (prefixes.Length == 0 || prefixes.Any(prefix => Matches(difference.Path, prefix)))).ToArray();
            foreach (var difference in evidence) _handled.Add(difference);
            if (evidence.Length == 0 || (severity == ISpyCompatibilitySeverity.Information && !includeInformation)) return;
            ISpyCompatibilityFinding finding = includeMetadata ? new ISpyDetailedCompatibilityFinding {
                Metadata = new ISpyCompatibilityMetadata { Before = before, After = after, Evidence = Array.AsReadOnly(evidence), Candidates = candidates }
            } : new ISpyCompatibilityFinding();
            findings.Add(finding with {
                RuleId = rule, Severity = severity, Impact = impact, Identity = (after ?? before)!.Identity,
                Message = message, Changes = changes ?? CompatibilityChanges.Create(before, after, evidence, candidates)
            });
        }
        public void Remaining() {
            if (differences.Any(difference => !_handled.Contains(difference)))
                Add("ContractChangeRequiresReview", ISpyCompatibilitySeverity.Review, Api | ISpyCompatibilityImpact.Behavior,
                    "Changed metadata is not conclusively classified by this rule set; review the typed evidence.");
        }
    }
}
