// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_a_mixed_slice_spans_backend_scopes : given.mixed_slice_generation
{
    static readonly BackendScopeKey _store = new() { Store = new() { Value = "dotnet://Banking/ReportingStore" } };

    GeneratedScreenplayDefinition _result = null!;
    GeneratedScreenplayDefinition _reversed = null!;

    void Establish() => Read =
    [
        .. Read.Select(fact => fact switch
        {
            ArtifactFact artifact => artifact with { Definition = artifact.Definition with { Key = artifact.Definition.Key with { Scope = _store } } },
            ArtifactPlacementFact placement => placement with { Artifact = placement.Artifact with { Scope = _store } },
            _ => fact
        }),
        new BackendScopeFact { Id = new() { Value = "reporting-store" }, Subject = _store.Store, Evidence = Read[0].Evidence, Definition = new() { Key = _store } }
    ];

    void Because()
    {
        var write = Contribution(Write);
        var read = new AdapterContribution { Adapter = OtherAdapter, Facts = Read };
        _result = Generator.Generate([write, read], Options);
        _reversed = Generator.Generate([read, write], Options);
    }

    [Fact] void should_generate_a_valid_definition() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_not_report_conflicting_slice_kinds() => _result.Diagnostics.Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.ConflictingSliceKind).ShouldBeFalse();
    [Fact] void should_warn_once_about_the_split() => _result.Diagnostics.Count(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.MixedSliceKindsSplit).ShouldEqual(1);
    [Fact] void should_place_the_command_in_its_own_slice() => _result.Source.ShouldContain("slice StateChange Write");
    [Fact] void should_place_the_scoped_read_model_in_its_own_slice() => _result.Source.ShouldContain("slice StateView View");
    [Fact] void should_keep_each_artifact_in_its_own_scope() => _result.Graph.Placements.Select(placement => placement.Artifact.Scope).ShouldContainOnly([null, _store]);
    [Fact] void should_not_depend_on_adapter_order() => _reversed.Source.ShouldEqual(_result.Source);
}
