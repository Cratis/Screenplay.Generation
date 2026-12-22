// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_enum_is_nominated_twice : given.an_atomic_enum_application
{
    DotNetProjectCompilation _project = null!;
    AdapterContribution _once = null!;
    AdapterContribution _twice = null!;
    AdapterContributionAdmissionResult _admission = null!;

    void Establish() => _project = EnumCommand("public enum Priority { High, Low }", "Priority Value");

    void Because()
    {
        var context = new DotNetAnalysisContext([_project]);
        _once = DotNetEnumConceptFacts.AddToAtomic(context, AtomicCommand(_project));
        _twice = DotNetEnumConceptFacts.AddToAtomic(context, _once);
        var descriptor = new AdapterDescriptor
        {
            Identity = Adapter,
            SourceLanguage = AdapterSourceLanguage.CSharp,
            Category = AdapterCategory.ApplicationFramework,
            EmittedFactCapabilities =
            [
                GenerationFactCapability.ArtifactDeclaration,
                GenerationFactCapability.ArtifactPlacement,
                GenerationFactCapability.ArtifactMemberDeclaration,
                GenerationFactCapability.ArtifactMemberTypeUse,
                GenerationFactCapability.ConceptRepresentation
            ]
        };
        _admission = AdapterContributionAdmission.Admit(descriptor, _twice, new FixtureSourceAuthority());
    }

    [Fact] void should_leave_the_contribution_admissible() => _admission.Diagnostics.Select(diagnostic => diagnostic.Code).ShouldBeEmpty();

    [Fact] void should_leave_the_facts_unchanged() => _twice.Facts.ShouldEqual((IEnumerable<GenerationFact>)_once.Facts);

    sealed class FixtureSourceAuthority : ISourceAuthorityValidator
    {
        public bool IsAuthoritative(SourceRange source) =>
            string.Equals(source.Path, "Ordering/PlaceOrder.cs", StringComparison.Ordinal) ||
            string.Equals(source.Path, "Ordering/Priority.cs", StringComparison.Ordinal);
    }
}
