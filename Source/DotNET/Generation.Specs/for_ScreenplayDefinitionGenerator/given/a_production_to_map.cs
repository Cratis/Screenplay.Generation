// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Semantics;

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.given;

public class a_production_to_map : a_lowering_fixture
{
    protected const string Command = "RegisterProject";
    protected const string Event = "ProjectRegistered";

    protected static PropertyDefinition Property(string name, string type = "String", bool isOptional = false) => new()
    {
        Name = name,
        Type = new TypeReferenceDefinition { Name = type, IsOptional = isOptional }
    };

    protected GenerationFact[] Registration(PropertyDefinition[]? commandProperties = null, PropertyDefinition[]? eventProperties = null) =>
    [
        .. Artifact(ArtifactKind.Command, Command, "Registration", GenerationSliceKind.StateChange, 1, properties: commandProperties ?? [Property("name"), Property("owner")]),
        .. Artifact(ArtifactKind.Event, Event, "Registration", GenerationSliceKind.StateChange, 2, properties: eventProperties ?? [Property("name"), Property("owner")]),
        Relation(RelationshipKind.Produces, Command, Event)
    ];

    protected static EventPropertyMapping Map(string eventProperty, string commandProperty) => new()
    {
        EventProperty = eventProperty,
        SourceKind = EventPropertySourceKind.CommandProperty,
        SourceProperty = commandProperty
    };

    protected static GenerationFactRecord MappingRecord(GeneratedScreenplayDefinition result) =>
        result.AdapterRun.Facts.Single(record => record.Fact is ProductionMappingFact);

    protected ProductionMappingFact Mappings(params EventPropertyMapping[] mappings) => MappingsFrom("first", null, mappings);

    protected ProductionMappingFact MappingsFrom(string id, string? discriminator, params EventPropertyMapping[] mappings) => new()
    {
        Id = new() { Value = $"production-mapping:{id}" },
        Subject = SubjectOf(Command),
        Definition = new()
        {
            Production = new()
            {
                Kind = RelationshipKind.Produces,
                Source = SubjectOf(Command),
                Target = SubjectOf(Event),
                Discriminator = discriminator
            },
            Mappings = mappings
        },
        Evidence = EvidenceAt($"Accounts/Registration/{Command}.cs", 7)
    };

    protected GeneratedScreenplayDefinition Generate(IEnumerable<GenerationFact> facts) => Generator.Generate(
        Snapshot(Completed(Adapter, [.. facts])),
        new ScreenplayGenerationOptions { Domain = "Banking" });

    protected GeneratedScreenplayDefinition GenerateFromTwoAdapters(GenerationFact[] shared, ProductionMappingFact first, ProductionMappingFact second, bool reversed = false)
    {
        var other = new AdapterIdentity { Id = "second-adapter", Version = "1.0.0" };
        AdapterRunRecord[] contributions =
        [
            Completed(Adapter, [.. shared, first]),
            Completed(other, [second with { Evidence = second.Evidence with { Adapter = other } }])
        ];

        return Generator.Generate(
            Snapshot(reversed ? [.. contributions.Reverse()] : contributions),
            new ScreenplayGenerationOptions { Domain = "Banking" });
    }

    protected static CompilationResult<SemanticCompilation> Bind(string source)
    {
        var catalog = SemanticIdentityCatalog.Empty(ApplicationIdentity.Create("Banking"));
        var document = SemanticSourceDocument.Create(catalog.ResolveDocument("model"), "model", "Model.play", source);
        return new SemanticModelCompiler().Compile("Banking", SemanticDocumentSet.Create([document], catalog));
    }
}
