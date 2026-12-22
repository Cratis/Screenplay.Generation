// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_mixed_slice_still_needs_splitting : given.mixed_slice_generation
{
    static readonly SubjectId _omittedSubject = SubjectOf("OmittedView");

    (GeneratedScreenplayDefinition Forward, GeneratedScreenplayDefinition Reversed) _withOmittedView;
    (GeneratedScreenplayDefinition Forward, GeneratedScreenplayDefinition Reversed) _withRepresentation;
    (GeneratedScreenplayDefinition Forward, GeneratedScreenplayDefinition Reversed) _withConceptOnlyMember;
    (GeneratedScreenplayDefinition Forward, GeneratedScreenplayDefinition Reversed) _withDocument;

    void Because()
    {
        var amount = Artifact(ArtifactKind.Concept, "Amount", "Shared", GenerationSliceKind.StateView, 3).OfType<ArtifactFact>().Single();
        var omitted = Artifact(ArtifactKind.ReadModel, "OmittedView", "Shared", GenerationSliceKind.StateView, 4, properties: [Property("total", "Amount", amount.Subject)])
            .Select(fact => fact is ArtifactPlacementFact placement ? placement with { MixedSliceFallback = new() { Slice = "Write", Evidence = placement.Evidence } } : fact);
        var stored = Artifact(ArtifactKind.Document, "Stored", "Shared", GenerationSliceKind.StateView, 5, properties: [Property("total", "Amount", amount.Subject)]);
        var representation = new ConceptRepresentationFact
        {
            Id = new() { Value = "amount-representation" }, Subject = amount.Subject, Evidence = amount.Evidence,
            Definition = new() { Concept = amount.Subject, Kind = ConceptRepresentationKind.Primitive, Primitive = GenerationPrimitiveKind.WholeNumber }
        };
        var view = Read.OfType<ArtifactFact>().Single();
        var typeUse = new ArtifactMemberTypeUseFact
        {
            Id = new() { Value = "view-total" }, Subject = view.Subject, Evidence = view.Evidence,
            Definition = new()
            {
                Member = new() { Artifact = view.Definition.Key, Name = "total" },
                Type = new() { Name = "Int", ObservedTypeSubject = amount.Subject }
            }
        };
        var policy = new TypeUseBindingPolicyFact
        {
            Id = new() { Value = "view-total:concept-only" }, Subject = view.Subject, Evidence = view.Evidence,
            Definition = new() { TypeUse = typeUse.Id, Policy = TypeUseBindingPolicyKind.ConceptOnlyWithUnboundFallback }
        };

        _withOmittedView = GenerateBoth([.. Write, amount, .. omitted], Read);
        _withRepresentation = GenerateBoth([.. Write, amount, representation], WithTotal(Property("total", "Amount", amount.Subject)));
        _withConceptOnlyMember = GenerateBoth([.. Write, amount], [.. WithTotal(Property("total", "Int", amount.Subject)), typeUse, policy]);
        _withDocument = GenerateBoth([.. Write, amount], [.. stored.Select(fact => fact with { Evidence = fact.Evidence with { Adapter = OtherAdapter } })]);
    }

    [Fact] void should_move_the_command_when_the_slice_has_a_representable_view() => _withOmittedView.Forward.Source.ShouldContain("slice StateChange Write");
    [Fact] void should_move_the_representable_view() => _withOmittedView.Forward.Source.ShouldContain("slice StateView View");
    [Fact] void should_record_both_renames_of_the_omitted_view() => _withOmittedView.Forward.Graph.PlacementNormalizations
        .Where(record => record.Artifact.Subject == _omittedSubject).Select(record => (record.AfterArtifact.Slice, record.Final.Slice)).ShouldEqual([("Write", "WriteStateView")]);
    [Fact] void should_include_the_omitted_views_own_inputs_in_its_move() => _withOmittedView.Forward.Graph.PlacementNormalizations
        .Where(record => record.Artifact.Subject == _omittedSubject).SelectMany(record => record.Inputs).Intersect(OmittedInputs()).ShouldContainOnly([.. OmittedInputs()]);
    [Fact] void should_not_use_the_omitted_view_as_evidence_for_other_moves() => _withOmittedView.Forward.Graph.PlacementNormalizations
        .Where(record => record.Artifact.Subject != _omittedSubject).SelectMany(record => record.Inputs).Intersect(OmittedInputs()).ShouldBeEmpty();
    [Fact] void should_not_use_the_omitted_view_as_evidence_for_split_diagnostics() => _withOmittedView.Forward.Diagnostics
        .Where(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.MixedSliceKindsSplit).SelectMany(diagnostic => diagnostic.Facts).Intersect(OmittedInputs()).ShouldBeEmpty();
    [Fact] void should_not_suffix_the_commands_slice() => _withOmittedView.Forward.Source.ShouldNotContain("slice StateChange WriteStateChange");
    [Fact] void should_keep_the_omitted_views_move_regardless_of_adapter_order() => _withOmittedView.Reversed.Graph.PlacementNormalizations
        .Where(record => record.Artifact.Subject == _omittedSubject).Select(record => (record.AfterArtifact.Slice, record.Final.Slice)).ShouldEqual([("Write", "WriteStateView")]);
    [Fact] void should_split_for_a_view_with_a_represented_concept() => _withRepresentation.Forward.Source.ShouldContain("slice StateView View");
    [Fact] void should_write_the_represented_type() => _withRepresentation.Forward.Source.ShouldContain("total Amount");
    [Fact] void should_split_for_a_view_with_an_unbound_fallback_type() => _withConceptOnlyMember.Forward.Source.ShouldContain("slice StateView View");
    [Fact] void should_write_the_unbound_fallback_type() => _withConceptOnlyMember.Forward.Source.ShouldContain("total Int");
    [Fact] void should_still_split_from_a_document_in_the_same_scope() => _withDocument.Forward.Source.ShouldContain("slice StateChange Write");
    [Fact] void should_keep_source_with_an_omitted_view_regardless_of_adapter_order() => _withOmittedView.Reversed.Source.ShouldEqual(_withOmittedView.Forward.Source);
    [Fact] void should_keep_source_with_a_represented_type_regardless_of_adapter_order() => _withRepresentation.Reversed.Source.ShouldEqual(_withRepresentation.Forward.Source);
    [Fact] void should_keep_source_with_a_fallback_type_regardless_of_adapter_order() => _withConceptOnlyMember.Reversed.Source.ShouldEqual(_withConceptOnlyMember.Forward.Source);
    [Fact] void should_keep_source_with_a_document_regardless_of_adapter_order() => _withDocument.Reversed.Source.ShouldEqual(_withDocument.Forward.Source);

    IEnumerable<FactId> OmittedInputs() => RunOf(_withOmittedView.Forward).Facts.Where(record => record.Fact.Subject == _omittedSubject).Select(record => record.Fact.Id);

    GenerationFact[] WithTotal(PropertyDefinition property) =>
        [.. Read.Select(fact => fact is ArtifactFact artifact ? artifact with { Definition = artifact.Definition with { Properties = [property] } } : fact)];

    (GeneratedScreenplayDefinition Forward, GeneratedScreenplayDefinition Reversed) GenerateBoth(GenerationFact[] write, GenerationFact[] read) =>
        (GenerateRun(write, read), GenerateRun(write, read, reverse: true));
}
