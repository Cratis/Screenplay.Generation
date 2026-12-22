// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_bindings_to_composites_in_a_cycle : given.a_report_fixture
{
    AdapterRunSnapshot _snapshot = null!;
    GenerationReportResult _result = null!;
    Dictionary<string, string?> _links = null!;

    void Establish()
    {
        var registered = new ArtifactKey { Subject = SubjectOf("Registered"), Kind = ArtifactKind.Event };
        var evidence = EvidenceAt("Registered.cs", 1);
        _snapshot = WithFacts(
        [
            .. Artifact(ArtifactKind.Event, "Registered", "Register", GenerationSliceKind.StateChange, 1, properties: [Property("node", "Node"), Property("contact", "Contact")]),
            Composite("Node", Property("edge", "Edge", SubjectOf("Edge"))),
            Composite("Edge", Property("node", "Node", SubjectOf("Node"))),
            Composite("Contact", Property("email", "String")),
            Binding("node", "Node"),
            Binding("contact", "Contact")
        ]);

        TypeUseBindingFact Binding(string member, string target) => new()
        {
            Id = new() { Value = $"binding:{member}" },
            Subject = registered.Subject,
            Evidence = evidence,
            Definition = new()
            {
                Member = new() { Artifact = registered, Name = member },
                Target = new() { Subject = SubjectOf(target), Kind = ArtifactKind.CompositeType }
            }
        };
    }

    void Because()
    {
        _result = Report(_snapshot);
        _links = Links(_result);
    }

    [Fact] void should_omit_the_cycle() => _result.Report!.Observations.Select(observation => observation.Code).ShouldContain(GenerationDiagnosticCodes.CyclicCompositeType);
    [Fact] void should_keep_the_binding_to_the_omitted_composite_represented() => _result.Report!.Facts.Single(fact => fact.Id == "binding:node").Disposition.ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_not_link_the_binding_to_the_omitted_composite() => _links["binding:node"].ShouldBeNull();
    [Fact] void should_link_the_binding_to_the_emitted_composite() => _links["binding:contact"].ShouldEqual("event:Accounts.Opening.Register.Registered");

    ArtifactFact Composite(string name, PropertyDefinition property) => new()
    {
        Id = new() { Value = $"type:{name}" },
        Subject = SubjectOf(name),
        Evidence = EvidenceAt($"{name}.cs", 1),
        Definition = new() { Key = new() { Subject = SubjectOf(name), Kind = ArtifactKind.CompositeType }, Name = name, Properties = [property] }
    };
}
