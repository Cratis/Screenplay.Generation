// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_a_composite_is_scoped : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because()
    {
        var scope = new BackendScopeKey { Store = Subject("Store") };
        var composite = Composite("Contact", Subject("Contact"), Property("name", "String"));
        _result = Generate(
            new BackendScopeFact
            {
                Id = new FactId { Value = "incidents:store" },
                Subject = scope.Store,
                Evidence = composite.Evidence with
                {
                    Source = new SourceRange { Path = "Incidents/Store.cs", StartLine = 1, StartColumn = 1, EndLine = 1, EndColumn = 10 }
                },
                Definition = new BackendScopeDefinition { Key = scope }
            },
            composite with { Definition = composite.Definition with { Key = composite.Definition.Key with { Scope = scope } } });
    }

    [Fact] void should_report_an_unsupported_artifact() => _result.Diagnostics.Select(_ => _.Code).ShouldContain(GenerationDiagnosticCodes.UnsupportedArtifact);
    [Fact] void should_not_declare_the_type() => (_result.Application.Types ?? []).ShouldBeEmpty();
}
