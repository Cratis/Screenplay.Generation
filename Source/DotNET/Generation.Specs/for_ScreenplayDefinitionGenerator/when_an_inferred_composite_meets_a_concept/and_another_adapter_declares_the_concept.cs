// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_an_inferred_composite_meets_a_concept;

public class and_another_adapter_declares_the_concept : given.a_composite_and_a_concept
{
    GeneratedScreenplayDefinition _forward = null!;
    GeneratedScreenplayDefinition _reverse = null!;
    GeneratedScreenplayDefinition _direct = null!;

    void Because()
    {
        var composite = Composite("InferredPermissions");
        var (field, use) = Field(composite, "bits", "Int");
        GenerationFact[] application = [.. Owner(TypeUseShapeKind.Optional, TypeUseShapeKind.Collection, TypeUseShapeKind.Named), composite, field, use];
        var concepts = ConceptFacts();
        var first = Completed(Adapter, application);
        var second = Completed(Other, concepts);
        _forward = Generator.Generate(Snapshot(first, second), Options);
        _reverse = Generator.Generate(Snapshot(second, first), Options);
        _direct = Generator.Generate([Contribution(application), new AdapterContribution { Adapter = Other, Facts = concepts }], Options);
    }

    [Fact] void should_succeed() => _forward.IsSuccess.ShouldBeTrue();
    [Fact] void should_keep_the_owner() => _forward.Source.ShouldContain("command SetPermissions");
    [Fact] void should_not_print_the_composite() => (_forward.Application.Types ?? []).ShouldBeEmpty();
    [Fact] void should_bind_the_member_to_the_concept_and_keep_its_shape() =>
        (Member(_forward).Type.Subject, Member(_forward).Type.TargetArtifactKind, Member(_forward).Type.IsOptional, Member(_forward).Type.IsCollection)
            .ShouldEqual((Target, (ArtifactKind?)ArtifactKind.Concept, true, true));
    [Fact] void should_not_report_composite_or_binding_errors() => _forward.Diagnostics
        .Select(diagnostic => diagnostic.Code)
        .Intersect(
        [
            GenerationDiagnosticCodes.ConflictingCompositeTypeName,
            GenerationDiagnosticCodes.ConflictingTypeUseTarget,
            GenerationDiagnosticCodes.IncompleteArtifactMember,
            GenerationDiagnosticCodes.OmittedGenerationFact
        ])
        .ShouldBeEmpty();
    [Fact] void should_keep_identical_source() => _reverse.Source.ShouldEqual(_forward.Source);
    [Fact] void should_keep_identical_diagnostics() => AdapterRunProjection(_reverse.Diagnostics).ShouldEqual(AdapterRunProjection(_forward.Diagnostics));
    [Fact] void should_keep_identical_fact_dispositions() => AdapterRunProjection(_reverse.AdapterRun!.Facts).ShouldEqual(AdapterRunProjection(_forward.AdapterRun!.Facts));
    [Fact] void should_keep_identical_lineage() => AdapterRunProjection(_reverse.AdapterRun!.Derivation).ShouldEqual(AdapterRunProjection(_forward.AdapterRun!.Derivation));
    [Fact] void should_apply_selection_to_direct_contributions() => _direct.Source.ShouldEqual(_forward.Source);
}
