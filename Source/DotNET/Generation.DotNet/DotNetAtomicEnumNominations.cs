// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet;

static class DotNetAtomicEnumNominations
{
    public static AdapterContribution AddTo(DotNetAnalysisContext context, AdapterContribution contribution)
    {
        var uses = contribution.Facts.OfType<ArtifactMemberTypeUseFact>()
            .Where(use => DotNetMemberTypeUses.NamesElementType(use) &&
                use.Evidence.Adapter == contribution.Adapter &&
                use.Definition.Type is { ObservedTypeSubject: not null, ObservedScope: null })
            .ToLookup(use => use.Definition.Type.ObservedTypeSubject!);
        var declared = contribution.Facts.OfType<ArtifactDeclarationFact>()
            .Where(IsUnscopedConcept).Select(fact => fact.Subject).ToHashSet();
        var nominating = uses.Where(group => group.Any(CanNominate)).Select(group => group.Key).ToHashSet();
        var candidates = nominating.Concat(declared.Where(uses.Contains)).ToHashSet();
        var nominations = new DotNetEnumFieldReferences(context).NominationsFor(candidates, contribution.Adapter);
        var emission = new AtomicEmission(contribution, declared);
        foreach (var nomination in nominations)
        {
            if (nominating.Contains(nomination.Subject) || nomination.HasUnpreservableNumbers)
            {
                emission.Add(nomination, uses[nomination.Subject]);
            }
        }

        return emission.ToContribution();
    }

    // The compatibility view keeps the enum target through at most one collection layer, so a wrapped element (E?, E[]) hides it.
    static bool CanNominate(ArtifactMemberTypeUseFact use) => !use.Definition.Type.Shape
        .SkipWhile(kind => kind != TypeUseShapeKind.Collection).Skip(1).Any(kind => kind != TypeUseShapeKind.Named);

    static bool IsUnscopedConcept(ArtifactDeclarationFact fact) =>
        fact.Definition.Artifact is { Kind: ArtifactKind.Concept, Scope: null };

    static ArtifactDeclarationFact YieldingDeclaration(DotNetEnumNomination nomination)
    {
        var subject = nomination.Subject;
        var name = nomination.Name;
        var evidence = nomination.Evidence;
        var id = new FactId { Value = DotNetEnumConceptFacts.ConceptId(evidence.Adapter, subject) };
        return new()
        {
            Id = id,
            Subject = subject,
            Evidence = evidence,
            Definition = new()
            {
                Artifact = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Concept },
                Name = name,
                File = evidence.Source?.Path,
                NameConflictYield = new()
                {
                    Diagnostic = new()
                    {
                        Code = DotNetEnumDiagnosticCodes.EnumConceptNameConflict,
                        Severity = GenerationDiagnosticSeverity.Warning,
                        Outcome = GenerationDiagnosticOutcome.Conflict,
                        Subject = subject,
                        Source = evidence.Source,
                        Facts = [id],
                        Message = $"Enum '{name}' shares its name with another source type or concept; it is not declared as a concept and its uses keep the plain type name without a concept reference"
                    }
                }
            }
        };
    }

    static TypeUseTargetOmittedFact OmittedTarget(ArtifactMemberTypeUseFact use, Evidence evidence, GenerationDiagnostic diagnostic) => new()
    {
        Id = new FactId { Value = $"{evidence.Adapter.Id}:enum-omitted:{use.Id.Value}" },
        Subject = use.Subject,
        Evidence = evidence,
        Definition = new() { Member = use.Definition.Member, Diagnostic = diagnostic }
    };

    sealed class AtomicEmission(AdapterContribution contribution, HashSet<SubjectId> declared)
    {
        readonly List<GenerationFact> _facts = [.. contribution.Facts];
        readonly List<GenerationDiagnostic> _diagnostics = [.. contribution.Diagnostics];
        readonly HashSet<SubjectId> _unnumberable = [];
        readonly HashSet<FactId> _factIds = [.. contribution.Facts.Select(fact => fact.Id)];
        readonly HashSet<ArtifactMemberKey> _omittedMembers =
        [
            .. contribution.Facts.OfType<TypeUseTargetOmittedFact>().Select(fact => fact.Definition.Member)
        ];

        public void Add(DotNetEnumNomination nomination, IEnumerable<ArtifactMemberTypeUseFact> uses)
        {
            if (nomination.Omission is { } omission)
            {
                AddOmission(nomination, uses, omission);
            }
            else if (nomination.Representation is { } representation)
            {
                if (declared.Add(nomination.Subject))
                {
                    _facts.Add(YieldingDeclaration(nomination));
                }

                if (_factIds.Add(representation.Id))
                {
                    _facts.Add(representation);
                }
            }
        }

        public AdapterContribution ToContribution() => contribution with
        {
            Facts = [.. _facts.Where(fact => fact is not ArtifactDeclarationFact declaration ||
                !IsUnscopedConcept(declaration) || !_unnumberable.Contains(declaration.Subject))],
            Diagnostics = _diagnostics
        };

        void AddOmission(DotNetEnumNomination nomination, IEnumerable<ArtifactMemberTypeUseFact> uses, GenerationDiagnostic omission)
        {
            if (nomination.HasUnpreservableNumbers)
            {
                _unnumberable.Add(nomination.Subject);
            }
            else if (declared.Contains(nomination.Subject))
            {
                ReportOmissionOnce(omission);
                return;
            }

            foreach (var use in uses.OrderBy(use => use.Id.Value, StringComparer.Ordinal))
            {
                if (_omittedMembers.Add(use.Definition.Member))
                {
                    _facts.Add(OmittedTarget(use, nomination.Evidence, omission));
                }
            }
        }

        void ReportOmissionOnce(GenerationDiagnostic omission)
        {
            if (!_diagnostics.Contains(omission))
            {
                _diagnostics.Add(omission);
            }
        }
    }
}
