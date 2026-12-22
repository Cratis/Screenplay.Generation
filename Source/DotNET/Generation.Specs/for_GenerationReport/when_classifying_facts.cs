// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_classifying_facts : Specification
{
    bool _hasExactlyOneEntryForEachFamily;
    GenerationFactDisposition[] _unmapped = [];

    void Because()
    {
        var types = new[] { typeof(GenerationFact).Assembly, typeof(ScreenplayDefinitionGenerator).Assembly }
            .Distinct().SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(GenerationFact))).ToHashSet();
        var entries = GenerationReportFactFamilies.Entries;
        _hasExactlyOneEntryForEachFamily = types.SetEquals(entries.Select(entry => entry.Type)) &&
            types.Count == entries.Length && entries.Select(entry => entry.Family).Distinct(StringComparer.Ordinal).Count() == entries.Length;
        _unmapped = [.. Enum.GetValues<GenerationFactDisposition>()
            .Where(disposition => disposition != GenerationFactDisposition.Unknown && GenerationReportFactFamilies.For(disposition) == GenerationReportDisposition.Unknown)];
    }

    [Fact] void should_classify_every_fact_family() => _hasExactlyOneEntryForEachFamily.ShouldBeTrue();
    [Fact] void should_map_every_known_disposition() => _unmapped.ShouldBeEmpty();
}
