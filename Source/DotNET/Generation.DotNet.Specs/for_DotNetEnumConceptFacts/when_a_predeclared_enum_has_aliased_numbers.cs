// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_a_predeclared_enum_has_aliased_numbers : given.an_enum_application
{
    AdapterContribution _contribution;
    GeneratedScreenplayDefinition _generated;

    void Because()
    {
        var project = ProjectWith("public enum Priority { Urgent = 1, Normal = 1, Low = 2 }");
        var type = TypeNamed(project.Compilation, "Ordering.Priority");
        var subject = project.SubjectForType(type);
        var registered = new ArtifactFact
        {
            Id = new FactId { Value = "registered:Priority" },
            Subject = subject,
            Evidence = DotNetSource.EvidenceFor(type, Adapter, project, EvidenceStrength.Exact),
            Definition = new ArtifactDefinition
            {
                Key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Concept },
                Name = type.Name
            }
        };
        _contribution = Nominate(project, Command(project), registered);
        _generated = Generate(_contribution);
    }

    [Fact] void should_report_the_numbering_once() => _contribution.Diagnostics.Single().Code.ShouldEqual(DotNetEnumDiagnosticCodes.EnumNumbersNotPreserved);
    [Fact] void should_not_print_the_predeclared_enum() => _generated.Source.ShouldNotContain("concept Priority");
    [Fact] void should_preserve_the_consumer_as_a_plain_type() => _generated.Source.ShouldContain("priority Priority");
}
