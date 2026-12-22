// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts.given;

public class an_atomic_enum_application : an_enum_application
{
    protected static AdapterContribution AtomicCommand(DotNetProjectCompilation project, params GenerationFact[] additionalFacts)
    {
        var type = TypeNamed(project.Compilation, "Ordering.PlaceOrder");
        var command = Command(project);
        var key = command.Definition.Key;
        return new()
        {
            Adapter = Adapter,
            Facts =
            [
                new ArtifactDeclarationFact
                {
                    Id = new FactId { Value = $"{Adapter.Id}:place-order" },
                    Subject = key.Subject,
                    Evidence = command.Evidence,
                    Definition = new() { Artifact = key, Name = type.Name }
                },
                new ArtifactPlacementFact
                {
                    Id = new FactId { Value = $"{Adapter.Id}:place-order:placement" },
                    Subject = key.Subject,
                    Evidence = command.Evidence,
                    Artifact = key,
                    Placement = new() { Module = "Ordering", Slice = "PlaceOrder", SliceKind = GenerationSliceKind.StateChange }
                },
                .. DotNetTypeUseFacts.Emit(type, key, new([project]), command.Evidence),
                .. additionalFacts
            ]
        };
    }

    protected static ArtifactDeclarationFact RegisteredConcept(DotNetProjectCompilation project, string metadataName)
    {
        var type = TypeNamed(project.Compilation, metadataName);
        var subject = project.SubjectForType(type);
        return new()
        {
            Id = new FactId { Value = $"{Adapter.Id}:registered:{subject.Value}" },
            Subject = subject,
            Evidence = DotNetSource.EvidenceFor(type, Adapter, project, EvidenceStrength.Exact),
            Definition = new() { Artifact = new() { Subject = subject, Kind = ArtifactKind.Concept }, Name = type.Name }
        };
    }
}
