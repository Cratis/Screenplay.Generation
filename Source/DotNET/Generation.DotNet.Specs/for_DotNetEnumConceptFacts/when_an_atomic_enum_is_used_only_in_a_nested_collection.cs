// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.for_DotNetEnumConceptFacts;

public class when_an_atomic_enum_is_used_only_in_a_nested_collection : given.an_atomic_enum_application
{
    const string Representable = "public enum Priority { High, Low }";
    const string Flags = "[System.Flags] public enum Priority { High = 1, Low = 2 }";

    readonly Dictionary<(string Collection, string Declaration), (AdapterContribution Before, AdapterContribution After)> _contributions = [];

    void Because()
    {
        foreach (var collection in new[] { "Priority[][]", "Priority[][]?", "List<List<Priority>>" })
        {
            foreach (var declaration in new[] { Representable, Flags })
            {
                var project = EnumCommand(declaration, $"{collection} Rows");
                var before = AtomicCommand(project);
                _contributions[(collection, declaration)] = (before, DotNetEnumConceptFacts.AddToAtomic(new([project]), before));
            }
        }
    }

    [Theory]
    [InlineData("Priority[][]", Representable)]
    [InlineData("Priority[][]?", Representable)]
    [InlineData("List<List<Priority>>", Representable)]
    [InlineData("Priority[][]", Flags)]
    [InlineData("Priority[][]?", Flags)]
    [InlineData("List<List<Priority>>", Flags)]
    void should_add_no_enum_facts_or_diagnostics(string collection, string declaration)
    {
        var (before, after) = _contributions[(collection, declaration)];
        after.Facts.Select(fact => fact.Id).ShouldContainOnly(before.Facts.Select(fact => fact.Id));
        after.Diagnostics.ShouldBeEmpty();
    }
}
