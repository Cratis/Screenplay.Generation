// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_nominating_representable_enums : given.an_enum_application
{
    static readonly SubjectId _priority = new() { Value = "dotnet://Ordering/Ordering/Ordering.Priority" };
    static readonly (string Declaration, string PropertyType)[] _cases =
    [
        ("public enum Priority { First, Second, Third }", "Priority"),
        ("public enum Priority : ulong { First = 0, Second = 1, Third = 2 }", "Priority?"),
        ("public enum Priority { First = 0, Second = 10, Third = 20 }", "Priority[]"),
        ("public enum Priority { First = 2, Second = 0, Third = 1 }", "System.Collections.Generic.IReadOnlyList<Priority>"),
        ("public enum Priority : long { First = int.MinValue, Second = -1, Third = int.MaxValue }", "Priority"),
        ("public enum Priority { First = 5, Second, Third }", "Priority"),
        ("public enum Priority : ulong { Urgent = 9, Normal = 1, Alias = 5, @low = 0 }", "Priority")
    ];
    AdapterContribution[] _contributions;
    GeneratedScreenplayDefinition[] _generated;

    void Because()
    {
        _contributions = [.. _cases.Select(input => Nominate(ProjectWith(input.Declaration, input.PropertyType)))];
        _generated = [.. _contributions.Select(Generate)];
    }

    [Theory]
    [InlineData(0, "first\n  second\n  third", null)]
    [InlineData(1, "first\n  second\n  third", null)]
    [InlineData(2, "first = 0\n  second = 10\n  third = 20", new[] { 0, 10, 20 })]
    [InlineData(3, "first = 2\n  second = 0\n  third = 1", new[] { 2, 0, 1 })]
    [InlineData(4, "first = -2147483648\n  second = -1\n  third = 2147483647", new[] { int.MinValue, -1, int.MaxValue })]
    [InlineData(5, "first = 5\n  second = 6\n  third = 7", new[] { 5, 6, 7 })]
    [InlineData(6, "urgent = 9\n  normal = 1\n  alias = 5\n  low = 0", new[] { 9, 1, 5, 0 })]
    void should_print_the_same_enum_as_critterstack(int index, string golden, int[]? numbers)
    {
        var result = _generated[index];
        result.IsSuccess.ShouldBeTrue();
        result.Source.ShouldContain($"concept Priority : Enum\n  file Ordering/Priority.cs\n  {golden}\n");
        Representation(index).Definition.EnumerationNumbers.ShouldEqual((IEnumerable<int>?)numbers);
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(1, true, false)]
    [InlineData(2, false, true)]
    [InlineData(3, false, true)]
    void should_bind_exactly_and_preserve_the_field_shape(int index, bool optional, bool collection) =>
        ((ArtifactFact)_contributions[index].Facts[0]).Definition.Properties.Single().Type.ShouldEqual(new TypeReferenceDefinition
        {
            Name = "Priority",
            Subject = _priority,
            IsOptional = optional,
            IsCollection = collection
        });

    [Fact] void should_keep_authored_member_names_in_order() => Representation(6).Definition.EnumerationValues.ShouldEqual("Urgent", "Normal", "Alias", "low");

    [Fact] void should_keep_critterstack_fact_identity_and_order() => _contributions[0].Facts.Select(fact => fact.Id.Value).ShouldEqual(
        ["command:PlaceOrder", "cratis.critter-stack:concept:dotnet://Ordering/Ordering/Ordering.Priority", "cratis.critter-stack:concept-representation:dotnet://Ordering/Ordering/Ordering.Priority"]);

    [Fact] void should_keep_the_same_exact_declaration_evidence_for_both_facts() => _contributions[0].Facts.Skip(1).Select(fact => fact.Evidence).ShouldEqual(
        Enumerable.Repeat(
            new Evidence
            {
                Adapter = Adapter,
                Strength = EvidenceStrength.Exact,
                Source = DeclarationRange(_cases[0].Declaration),
                Explanation = "Authored enum 'Priority' declares its named values"
            },
            2));

    [Fact] void should_not_report_nomination_diagnostics() => _contributions.SelectMany(contribution => contribution.Diagnostics).ShouldBeEmpty();

    ConceptRepresentationFact Representation(int index) => _contributions[index].Facts.OfType<ConceptRepresentationFact>().Single();
}
