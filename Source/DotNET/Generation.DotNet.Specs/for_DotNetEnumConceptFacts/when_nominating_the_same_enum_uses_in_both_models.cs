// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_nominating_the_same_enum_uses_in_both_models : given.an_atomic_enum_application
{
    DotNetProjectCompilation _project = null!;
    AdapterContribution _legacy = null!;
    AdapterContribution _atomic = null!;
    ConceptRepresentationFact _legacyRepresentation = null!;
    ConceptRepresentationFact _atomicRepresentation = null!;

    void Establish() => _project = ProjectWith(true,
        new SourceFile("/workspace/Ordering/Priority.cs", "namespace Ordering; public enum Priority { Urgent = 9, Normal = 1, @low = 0 }"),
        new SourceFile("/workspace/Ordering/Options.cs", "namespace Ordering; [System.Flags] public enum Options { First = 1, Second = 2 }"),
        new SourceFile("/workspace/Ordering/PlaceOrder.cs", "namespace Ordering; public record PlaceOrder(Priority Priority, Options Options);"));

    void Because()
    {
        _legacy = Nominate(_project);
        _atomic = DotNetEnumConceptFacts.AddToAtomic(new([_project]), AtomicCommand(_project));
        _legacyRepresentation = _legacy.Facts.OfType<ConceptRepresentationFact>().Single();
        _atomicRepresentation = _atomic.Facts.OfType<ConceptRepresentationFact>().Single();
    }

    [Fact] void should_emit_the_same_representation_kind() =>
        _atomicRepresentation.Definition.Kind.ShouldEqual(_legacyRepresentation.Definition.Kind);

    [Fact] void should_preserve_the_same_authored_names_in_order() =>
        _atomicRepresentation.Definition.EnumerationValues.ShouldEqual((IEnumerable<string>)_legacyRepresentation.Definition.EnumerationValues);

    [Fact] void should_preserve_the_same_member_numbers_in_order() =>
        _atomicRepresentation.Definition.EnumerationNumbers.ShouldEqual((IEnumerable<int>?)_legacyRepresentation.Definition.EnumerationNumbers);

    [Fact] void should_use_the_same_authored_evidence() => _atomicRepresentation.Evidence.ShouldEqual(_legacyRepresentation.Evidence);

    [Fact] void should_attach_the_same_located_omission_diagnostic_to_the_flags_type_use() =>
        _atomic.Facts.OfType<TypeUseTargetOmittedFact>().Single().Definition.Diagnostic.ShouldEqual(_legacy.Diagnostics.Single());
}
