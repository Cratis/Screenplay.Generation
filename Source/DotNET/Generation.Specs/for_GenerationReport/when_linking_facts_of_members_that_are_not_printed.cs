// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_facts_of_members_that_are_not_printed : given.a_report_fixture
{
    GenerationReportResult _result = null!;
    Dictionary<string, string?> _links = null!;

    AdapterRunSnapshot _snapshot = null!;

    void Establish()
    {
        var reducer = new ArtifactKey { Subject = SubjectOf("UpdateAccount"), Kind = ArtifactKind.Reducer };
        var contact = new ArtifactKey { Subject = SubjectOf("Contact"), Kind = ArtifactKind.CompositeType };
        var evidence = EvidenceAt("UpdateAccount.cs", 1);
        _snapshot = WithFacts(
        [
            .. Artifact(ArtifactKind.ReadModel, "Account", "View", GenerationSliceKind.StateView, 1, properties: [Property("owner", "String")]),
            .. Artifact(ArtifactKind.Event, "Registered", "View", GenerationSliceKind.StateView, 2),
            .. Artifact(ArtifactKind.Reducer, "UpdateAccount", "View", GenerationSliceKind.StateView, 3, properties: [Property("accountId", "Uuid"), Property("contact", "Contact")]),
            new ArtifactFact
            {
                Id = new() { Value = "type:Contact" },
                Subject = contact.Subject,
                Evidence = EvidenceAt("Contact.cs", 1),
                Definition = new() { Key = contact, Name = "Contact", Properties = [Property("email", "String")] }
            },
            Relation(RelationshipKind.Builds, "UpdateAccount", "Account"),
            Relation(RelationshipKind.Consumes, "UpdateAccount", "Registered"),
            new ArtifactMemberRoleFact
            {
                Id = new() { Value = "role:accountId" },
                Subject = reducer.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = reducer, Name = "accountId" }, Role = ArtifactMemberRoleKind.EventSourceIdentifier }
            },
            new TypeUseBindingFact
            {
                Id = new() { Value = "binding:contact" },
                Subject = reducer.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = reducer, Name = "contact" }, Target = contact }
            }
        ]);
    }

    void Because()
    {
        _result = Report(_snapshot);
        _links = Links(_result);
    }

    [Fact] void should_keep_the_role_represented() => DispositionOf("role:accountId").ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_keep_the_binding_represented() => DispositionOf("binding:contact").ShouldEqual(GenerationReportDisposition.Represented);
    [Fact] void should_not_link_the_role() => _links["role:accountId"].ShouldBeNull();
    [Fact] void should_not_link_the_binding() => _links["binding:contact"].ShouldBeNull();

    GenerationReportDisposition DispositionOf(string id) => _result.Report!.Facts.Single(fact => fact.Id == id).Disposition;
}
