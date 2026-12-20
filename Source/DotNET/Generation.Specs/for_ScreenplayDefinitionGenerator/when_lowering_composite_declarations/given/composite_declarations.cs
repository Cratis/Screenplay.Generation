// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations.given;

public class composite_declarations : for_ScreenplayDefinitionGenerator.given.a_generator
{
    protected static SubjectId Subject(string name) => new() { Value = $"dotnet://Incidents/Types.{name}" };

    protected static PropertyDefinition Property(string name, string type, SubjectId subject, bool isCollection = false, bool isOptional = false) => new()
    {
        Name = name,
        Type = new TypeReferenceDefinition { Name = type, Subject = subject, IsCollection = isCollection, IsOptional = isOptional }
    };

    protected ArtifactFact Composite(string name, SubjectId subject, params PropertyDefinition[] properties) => new()
    {
        Id = new FactId { Value = $"composite:{subject.Value}" },
        Subject = subject,
        Definition = new ArtifactDefinition
        {
            Key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.CompositeType },
            Name = name,
            File = $"Incidents/{name}.cs",
            Properties = properties
        },
        Evidence = new Evidence { Adapter = Adapter, Strength = EvidenceStrength.Exact }
    };

    protected GenerationFact[] NestedTypes() =>
    [
        .. Event("IncidentLogged", "LogIncident", Property("contact", "Contact", Subject("Contact"))),
        Composite("Phone", Subject("Phone"), Property("number", "String")),
        Composite(
            "Contact",
            Subject("Contact"),
            Property("address", "Address", Subject("Address"), isOptional: true),
            Property("phones", "Phone", Subject("Phone"), isCollection: true)),
        Composite("Address", Subject("Address"), Property("line", "String"))
    ];

    protected GeneratedScreenplayDefinition Generate(params GenerationFact[] facts) =>
        Generator.Generate(Snapshot(Completed(Adapter, facts)), new ScreenplayGenerationOptions { Domain = "Incidents" });
}
