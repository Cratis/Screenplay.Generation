// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_a_name_collision_spans_contributions : given.an_enum_application
{
    const string Declaration = "public enum Priority { Normal, Urgent }";
    static readonly AdapterIdentity _otherAdapter = new() { Id = "independent", Version = "1.0.0" };
    SubjectId _priority;
    ArtifactFact _independentConcept;
    ArtifactFact _unboundConsumer;
    IReadOnlyList<AdapterContribution> _colliding;
    IReadOnlyList<AdapterContribution> _capturing;

    void Establish()
    {
        var project = ProjectWith(Declaration);
        _priority = project.SubjectForType(TypeNamed(project.Compilation, "Ordering.Priority"));
        var other = ProjectWith(true, new SourceFile("/workspace/Ordering/OtherPriority.cs", """
            namespace Other { public sealed record Priority(string Value); }
            namespace Ordering { public sealed record SubmitOrder(Other.Priority Priority); }
            """));
        var wrapper = TypeNamed(other.Compilation, "Other.Priority");
        var subject = other.SubjectForType(wrapper);
        _independentConcept = new()
        {
            Id = new FactId { Value = "independent:registered-priority" },
            Subject = subject,
            Evidence = DotNetSource.EvidenceFor(wrapper, _otherAdapter, other, EvidenceStrength.Exact),
            Definition = new ArtifactDefinition { Key = new ArtifactKey { Subject = subject, Kind = ArtifactKind.Concept }, Name = wrapper.Name }
        };
        var command = Command(other, "SubmitOrder");
        _unboundConsumer = command with { Evidence = command.Evidence with { Adapter = _otherAdapter } };
    }

    void Because()
    {
        var enums = Nominate(ProjectWith(Declaration));
        _colliding = DotNetEnumConceptFacts.WithoutConflictingNames([enums, new() { Adapter = _otherAdapter, Facts = [_independentConcept] }]);
        _capturing = DotNetEnumConceptFacts.WithoutCapturedNames([enums, new() { Adapter = _otherAdapter, Facts = [_unboundConsumer] }]);
    }

    [Fact] void should_preserve_the_independently_declared_concept() => _colliding[1].Facts.Single().ShouldEqual(_independentConcept);

    [Fact] void should_preserve_the_other_contributions_unbound_consumer() => _capturing[1].Facts.Single().ShouldEqual(_unboundConsumer);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_remove_the_conflicting_concept_and_leave_its_consumer_unbound(bool capture) =>
        ((ArtifactFact)Contributions(capture)[0].Facts.Single()).Definition.Properties.Single().Type.ShouldEqual(new TypeReferenceDefinition { Name = "Priority" });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_report_one_located_conflict_on_the_enum_contribution(bool capture)
    {
        var diagnostic = Contributions(capture).SelectMany(contribution => contribution.Diagnostics).Single();
        (diagnostic.Code, diagnostic.Outcome, diagnostic.Subject, diagnostic.Source).ShouldEqual((
            DotNetEnumDiagnosticCodes.EnumConceptNameConflict, GenerationDiagnosticOutcome.Conflict, _priority, DeclarationRange(Declaration)));
        Contributions(capture)[1].Diagnostics.ShouldBeEmpty();
    }

    IReadOnlyList<AdapterContribution> Contributions(bool capture) => capture ? _capturing : _colliding;
}
