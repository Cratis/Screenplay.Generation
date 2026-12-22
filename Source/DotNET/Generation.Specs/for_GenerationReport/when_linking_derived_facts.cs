// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_derived_facts : given.a_report_fixture
{
    const string Command = "command:Accounts.Opening.Register.Register";
    Dictionary<string, string?> _links = null!;

    AdapterRunSnapshot _snapshot = null!;

    void Establish()
    {
        var command = new ArtifactKey { Subject = SubjectOf("Register"), Kind = ArtifactKind.Command };
        var contact = new ArtifactKey { Subject = SubjectOf("Contact"), Kind = ArtifactKind.CompositeType };
        var evidence = EvidenceAt("Register.cs", 1);
        _snapshot = WithFacts(
        [
            .. Artifact(ArtifactKind.Command, "Register", "Register", GenerationSliceKind.StateChange, 1, properties: [Property("accountId", "Uuid"), Property("contact", "Contact")]),
            new ArtifactFact
            {
                Id = new() { Value = "type:Contact" },
                Subject = contact.Subject,
                Evidence = EvidenceAt("Contact.cs", 1),
                Definition = new() { Key = contact, Name = "Contact", Properties = [Property("email", "String")] }
            },
            new ArtifactMemberRoleFact
            {
                Id = new() { Value = "role:accountId" },
                Subject = command.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = command, Name = "accountId" }, Role = ArtifactMemberRoleKind.EventSourceIdentifier }
            },
            new TypeUseBindingFact
            {
                Id = new() { Value = "binding:contact" },
                Subject = command.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = command, Name = "contact" }, Target = contact }
            }
        ]);
    }

    void Because() => _links = Links(Report(_snapshot));

    [Fact] void should_link_the_role_to_the_command() => _links["role:accountId"].ShouldEqual(Command);
    [Fact] void should_link_the_binding_to_the_command() => _links["binding:contact"].ShouldEqual(Command);
    [Fact] void should_not_link_the_superseded_command_fact() => _links["artifact:Register"].ShouldBeNull();
}
