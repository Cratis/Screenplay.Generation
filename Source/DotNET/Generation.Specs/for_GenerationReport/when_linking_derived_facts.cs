// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_linking_derived_facts : given.a_report_fixture
{
    Dictionary<string, string?> _links = null!;

    void Because()
    {
        var command = new ArtifactKey { Subject = SubjectOf("Register"), Kind = ArtifactKind.Command };
        var @event = new ArtifactKey { Subject = SubjectOf("Registered"), Kind = ArtifactKind.Event };
        var evidence = EvidenceAt("Register.cs", 1);
        _links = Links(Report(WithFacts(
        [
            .. Artifact(ArtifactKind.Command, "Register", "Register", GenerationSliceKind.StateChange, 1, properties: [Property("accountId", "Uuid"), Property("registered", "Registered")]),
            .. Artifact(ArtifactKind.Event, "Registered", "Register", GenerationSliceKind.StateChange, 2),
            new ArtifactMemberRoleFact
            {
                Id = new() { Value = "role:accountId" },
                Subject = command.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = command, Name = "accountId" }, Role = ArtifactMemberRoleKind.EventSourceIdentifier }
            },
            new TypeUseBindingFact
            {
                Id = new() { Value = "binding:registered" },
                Subject = command.Subject,
                Evidence = evidence,
                Definition = new() { Member = new() { Artifact = command, Name = "registered" }, Target = @event }
            }
        ])));
    }

    [Fact] void should_link_the_role_to_the_command() => _links["role:accountId"].ShouldEqual(_links["artifact:Register"]);
    [Fact] void should_link_the_binding_to_the_command() => _links["binding:registered"].ShouldEqual(_links["artifact:Register"]);
    [Fact] void should_have_a_link_for_the_command() => _links["artifact:Register"].ShouldNotBeNull();
}
