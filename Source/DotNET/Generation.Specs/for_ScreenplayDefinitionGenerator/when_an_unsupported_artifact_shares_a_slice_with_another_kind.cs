// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator;

public class when_an_unsupported_artifact_shares_a_slice_with_another_kind : given.mixed_slice_generation
{
    static readonly BackendScopeKey _store = new() { Store = new() { Value = "dotnet://Banking/ReportingStore" } };

    GeneratedScreenplayDefinition _result = null!;

    void Because()
    {
        GenerationFact[] document =
        [
            .. Artifact(ArtifactKind.Document, "Stored", "Shared", GenerationSliceKind.StateView, 3).Select(fact => fact switch
            {
                ArtifactFact artifact => artifact with { Definition = artifact.Definition with { Key = artifact.Definition.Key with { Scope = _store } } },
                ArtifactPlacementFact placement => placement with { Artifact = placement.Artifact with { Scope = _store } },
                _ => fact
            }),
            new BackendScopeFact { Id = new() { Value = "reporting-store" }, Subject = _store.Store, Evidence = Write[0].Evidence, Definition = new() { Key = _store } }
        ];
        _result = Generator.Generate([Contribution([.. Write, .. document])], Options);
    }

    [Fact] void should_generate_a_valid_definition() => _result.IsSuccess.ShouldBeTrue();
    [Fact] void should_keep_the_slice_name() => _result.Source.ShouldContain("slice StateChange Shared");
    [Fact] void should_not_report_a_split() => _result.Diagnostics.Any(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.MixedSliceKindsSplit).ShouldBeFalse();
}
