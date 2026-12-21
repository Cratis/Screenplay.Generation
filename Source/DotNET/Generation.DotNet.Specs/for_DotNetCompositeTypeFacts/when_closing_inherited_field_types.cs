// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetCompositeTypeFacts;

public class when_closing_inherited_field_types : given.a_field_type_closure
{
    DotNetProjectCompilation _project;
    DotNetCompositeTypeClosure _result;

    void Establish() => _project = ProjectWith(
        new SourceFile("/workspace/Shapes/Fields.cs", """
            using System;
            namespace Shapes;
            public sealed record IncidentLogged(IncidentResponse.FromAgent Response);
            public abstract partial record IncidentResponse
            {
                public sealed record FromAgent(Guid AgentId, string Content, bool VisibleToCustomer) : IncidentResponse(Content);
                public string Content { get; init; }
                public AgentDetails Details { get; init; } = new("Support");
                private IncidentResponse(string content) { Content = content; }
            }
            public sealed partial record AgentDetails(string Team);
            """),
        new SourceFile("/workspace/Shapes/Fields.g.cs", """
            namespace Shapes;
            public abstract partial record IncidentResponse { public string GeneratedBaseMember { get; init; } = ""; }
            public sealed partial record AgentDetails { public string DisplayName { get; init; } = ""; }
            """));

    void Because() => _result = Emit(_project, "IncidentLogged");

    [Fact] void should_keep_declared_members_before_authored_base_members() => _result.Facts.OfType<ArtifactMemberDeclarationFact>()
        .Where(fact => fact.Subject == SubjectOf("IncidentResponse+FromAgent"))
        .OrderBy(fact => fact.Definition.DeclarationOrder)
        .Select(fact => fact.Definition.Member.Name)
        .ShouldEqual("agentId", "visibleToCustomer", "content", "details");

    [Theory]
    [InlineData("IncidentResponse+FromAgent", "content")]
    [InlineData("AgentDetails", "displayName")]
    void should_keep_the_string_member_type(string owner, string member) => MemberType(owner, member).Name.ShouldEqual("String");

    [Fact] void should_reference_the_exact_inherited_field_type() => MemberType("IncidentResponse+FromAgent", "details")
        .ObservedTypeSubject.ShouldEqual(SubjectOf("AgentDetails"));

    [Fact] void should_nominate_the_composite_reached_only_through_the_base_member() => _result.Facts.OfType<ArtifactFact>()
        .Count(fact => fact.Definition.Key.Kind == ArtifactKind.CompositeType && fact.Subject == SubjectOf("AgentDetails"))
        .ShouldEqual(1);

    SubjectId SubjectOf(string name) => _project.SubjectForType(TypeIn(_project, name));

    TypeUseDefinition MemberType(string owner, string member) => _result.Facts.OfType<ArtifactMemberTypeUseFact>()
        .Single(fact => fact.Subject == SubjectOf(owner) && fact.Definition.Member.Name == member).Definition.Type;
}
