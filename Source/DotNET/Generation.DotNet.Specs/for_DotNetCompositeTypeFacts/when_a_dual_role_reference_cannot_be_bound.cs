// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_a_dual_role_reference_cannot_be_bound : given.a_field_type_closure
{
    (Result Legacy, Result OptIn) _unlistedOwner;
    (Result Legacy, Result OptIn) _abstractTarget;

    void Because()
    {
        _unlistedOwner = Generate("public sealed record Movement(int Distance);", includeOther: true);
        _abstractTarget = Generate("public abstract record Movement(int Distance);", includeOther: false);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    void should_add_no_facts_that_the_symbol_only_closure_did_not_add(bool includeOther)
    {
        var (legacy, optIn) = includeOther ? _unlistedOwner : _abstractTarget;
        optIn.Closure.Facts.ShouldEqual(legacy.Closure.Facts);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    void should_keep_the_symbol_only_closure_diagnostics(bool includeOther)
    {
        var (legacy, optIn) = includeOther ? _unlistedOwner : _abstractTarget;
        JsonSerializer.Serialize(optIn.Closure.Diagnostics).ShouldEqual(JsonSerializer.Serialize(legacy.Closure.Diagnostics));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    void should_lower_the_same_source_as_the_symbol_only_closure(bool includeOther)
    {
        var (legacy, optIn) = includeOther ? _unlistedOwner : _abstractTarget;
        optIn.Definition.Source.ShouldEqual(legacy.Definition.Source);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    void should_keep_the_symbol_only_pipeline_diagnostics(bool includeOther)
    {
        var (legacy, optIn) = includeOther ? _unlistedOwner : _abstractTarget;
        JsonSerializer.Serialize(optIn.Definition.Diagnostics).ShouldEqual(JsonSerializer.Serialize(legacy.Definition.Diagnostics));
    }

    [Fact] void should_keep_the_legacy_omission_of_the_consumer() => _unlistedOwner.OptIn.Definition.Source.ShouldNotContain("event Travel");

    [Fact] void should_keep_the_legacy_missing_concept_warning() => _unlistedOwner.OptIn.Definition.Diagnostics
        .Select(diagnostic => diagnostic.Code).ShouldContain(GenerationDiagnosticCodes.MissingConceptReference);

    static (Result Legacy, Result OptIn) Generate(string movement, bool includeOther)
    {
        var project = ProjectWith($$"""
            namespace Shapes;
            public sealed record Travel(Movement[] Movements);
            public sealed record Review(Movement[] Reviewed);
            {{movement}}
            """);
        var context = new DotNetAnalysisContext([project]);
        var roots = new[] { Root(project, "Travel", ArtifactKind.Event), Root(project, "Movement", ArtifactKind.Event) };
        var events = includeOther ? [.. roots, Root(project, "Review", ArtifactKind.Event)] : roots;
        var contribution = new AdapterContribution
        {
            Adapter = Adapter,
            Facts = [.. events.SelectMany(root => EmitEvent(root, project, context))]
        };
        var declared = new HashSet<SubjectId>();
        var legacy = DotNetCompositeTypeFacts.Emit([.. roots.Select(root => root.Key)], declared, context, Adapter);
        var optIn = DotNetCompositeTypeFacts.EmitForArtifacts(roots, declared, context, contribution);
        return (Lower(contribution, legacy), Lower(contribution, optIn));
    }

    static Result Lower(AdapterContribution contribution, DotNetCompositeTypeClosure closure) => new(
        closure,
        new ScreenplayDefinitionGenerator().Generate(
            [contribution with { Facts = [.. contribution.Facts, .. closure.Facts], Diagnostics = closure.Diagnostics }],
            new ScreenplayGenerationOptions { Domain = "Shapes" }));

    sealed record Result(DotNetCompositeTypeClosure Closure, GeneratedScreenplayDefinition Definition);
}
