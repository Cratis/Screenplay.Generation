// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_generating_canonical_field_shapes : given.a_field_type_closure
{
    GeneratedScreenplayDefinition _result;

    void Because()
    {
        var project = ProjectWith("""
            using System;
            using System.Collections.Generic;
            namespace Shapes;
            public sealed record LogIncident(Contact Contact);
            public sealed record IncidentLogged(Contact Contact);
            public sealed record Contact(string Name);
            public sealed record Stop(TimeOnly Time);
            public sealed record Travel(List<Movement> Movements, List<Stop> Stops);
            public sealed record Movement(int Distance);
            """);
        var context = new DotNetAnalysisContext([project]);
        var names = new[] { "LogIncident", "IncidentLogged", "Stop", "Travel", "Movement" };
        var roots = names.Select(name => TypeIn(project, name)).ToArray();
        var closure = DotNetCompositeTypeFacts.Emit(roots, new HashSet<SubjectId>(), context, Adapter);
        var facts = roots.SelectMany(type => EmitRoot(type, project, context)).Concat(closure.Facts).ToArray();
        _result = new ScreenplayDefinitionGenerator().Generate(
            [new AdapterContribution { Adapter = Adapter, Facts = facts, Diagnostics = closure.Diagnostics }],
            new ScreenplayGenerationOptions { Domain = "Shapes" });
    }

    [Fact] void should_declare_the_contact_type() => _result.Source.ShouldContain("type Contact");
    [Fact] void should_not_report_unknown_type_contact() => _result.Diagnostics.Any(_ =>
        _.Code == "PLAY0165" && _.Message.Contains("'Contact'", StringComparison.Ordinal)).ShouldBeFalse();
    [Theory]
    [InlineData("contact Contact")]
    [InlineData("time TimeOnly")]
    [InlineData("movements Movement[]")]
    [InlineData("stops Stop[]")]
    void should_keep_every_field(string field) => _result.Source.ShouldContain(field);
    [Fact] void should_report_time_only_as_unsupported() => _result.Diagnostics.Count(_ => _.Code == DotNetFieldTypeDiagnosticCodes.UnsupportedFieldType).ShouldEqual(1);
    [Fact] void should_report_movement_and_stop_as_artifact_field_types() => _result.Diagnostics.Count(_ => _.Code == DotNetFieldTypeDiagnosticCodes.ArtifactUsedAsFieldType).ShouldEqual(2);
    [Fact] void should_still_compile() => _result.IsSuccess.ShouldBeTrue();

    static GenerationFact[] EmitRoot(INamedTypeSymbol type, DotNetProjectCompilation project, DotNetAnalysisContext context)
    {
        var evidence = DotNetSource.EvidenceFor(type, Adapter, project, EvidenceStrength.Exact);
        var artifact = new ArtifactKey
        {
            Subject = project.SubjectForType(type),
            Kind = type.Name == "LogIncident" ? ArtifactKind.Command : ArtifactKind.Event
        };
        var members = DotNetTypeUseFacts.Emit(type, artifact, context, evidence);
        return
        [
            new ArtifactDeclarationFact
            {
                Id = new FactId { Value = $"example:{type.Name}:declaration" },
                Subject = artifact.Subject,
                Evidence = evidence,
                Definition = new ArtifactDeclarationDefinition { Artifact = artifact, Name = type.Name }
            },
            new ArtifactPlacementFact
            {
                Id = new FactId { Value = $"example:{type.Name}:placement" },
                Subject = artifact.Subject,
                Evidence = evidence,
                Artifact = artifact,
                Placement = new ArtifactPlacement
                {
                    Module = "Shapes",
                    Features = ["FieldShapes"],
                    Slice = string.Equals(type.Name, "LogIncident", StringComparison.Ordinal) ||
                        string.Equals(type.Name, "IncidentLogged", StringComparison.Ordinal) ? "Incident" : "Trip",
                    SliceKind = GenerationSliceKind.StateChange
                }
            },
            .. members,

            // Keep the adapter's existing unbound fallback for the two explicitly unsupported artifact-as-value members.
            .. members.OfType<ArtifactMemberTypeUseFact>().Where(_ => type.Name == "Travel").Select(observation => new TypeUseBindingPolicyFact
            {
                Id = new FactId { Value = $"{observation.Id.Value}:policy" },
                Subject = observation.Subject,
                Evidence = observation.Evidence,
                Definition = new TypeUseBindingPolicyDefinition { TypeUse = observation.Id, Policy = TypeUseBindingPolicyKind.ConceptOnlyWithUnboundFallback }
            })
        ];
    }
}
