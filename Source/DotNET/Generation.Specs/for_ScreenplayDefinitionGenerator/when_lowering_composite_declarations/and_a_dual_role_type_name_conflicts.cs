// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_lowering_composite_declarations;

public class and_a_dual_role_type_name_conflicts : given.composite_declarations
{
    GeneratedScreenplayDefinition _result;

    void Because() => _result = Generate(
    [
        .. Concept("Movement", GenerationPrimitiveKind.WholeNumber).Facts,
        Composite("Leg", Subject("Other.Leg"), Property("distance", "Int")),
        .. OccurrenceAndConsumer("Movement", "RecordMovement", "movements"),
        .. OccurrenceAndConsumer("Leg", "RecordLeg", "legs"),
        .. OccurrenceAndConsumer("Date", "RecordDate", "dates")
    ]);

    [Fact] void should_report_the_concept_composite_and_primitive_name_conflicts() => _result.Diagnostics
        .Count(diagnostic => diagnostic.Code == GenerationDiagnosticCodes.ConflictingCompositeTypeName).ShouldEqual(3);

    [Fact] void should_omit_the_conflicting_value_types() => (_result.Application.Types ?? []).ShouldBeEmpty();

    [Theory]
    [InlineData("movements Movement[]")]
    [InlineData("legs Leg[]")]
    [InlineData("dates Date[]")]
    void should_keep_the_plain_member_type(string member) => _result.Source.ShouldContain(member);

    GenerationFact[] OccurrenceAndConsumer(string name, string consumer, string member)
    {
        var occurrence = Event(name, consumer, Property("distance", "Int"));
        var subject = occurrence.OfType<ArtifactFact>().Single().Subject;
        var composite = Composite(name, subject, Property("distance", "Int"));
        var referencing = Event(consumer, consumer, Property(member, name, subject, isCollection: true));
        var owner = referencing.OfType<ArtifactFact>().Single();
        var binding = new TypeUseBindingFact
        {
            Id = new() { Value = $"binding:{consumer}:{member}" },
            Subject = owner.Subject,
            Evidence = owner.Evidence,
            Definition = new()
            {
                Member = new() { Artifact = owner.Definition.Key, Name = member },
                Target = composite.Definition.Key
            }
        };
        return [.. occurrence, composite, .. referencing, binding];
    }
}
