// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_two_adapters_that_disagree : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;
    GeneratedScreenplayDefinition _reversed;

    void Because()
    {
        var first = MappingsFrom("first", null, Map("name", "name"), Map("owner", "owner"));
        var second = MappingsFrom("second", null, Map("name", "owner"), Map("owner", "owner"));
        _result = GenerateFromTwoAdapters(Registration(), first, second);
        _reversed = GenerateFromTwoAdapters(Registration(), first, second, reversed: true);
    }

    [Fact] void should_keep_the_production_without_mappings() => _result.Source.ShouldNotContain(" = ");
    [Fact] void should_report_only_the_conflict() => _result.Diagnostics.Select(_ => (_.Code, _.Severity, _.Outcome)).ShouldContainOnly(("GEN0111", GenerationDiagnosticSeverity.Error, GenerationDiagnosticOutcome.Conflict));
    [Fact] void should_keep_all_facts_as_evidence() => _result.Diagnostics.Single().Facts.Select(_ => _.Value).ShouldContainOnly("production-mapping:first", "production-mapping:second");
    [Fact] void should_mark_both_facts_as_conflicted() => _result.AdapterRun.Facts.Where(record => record.Fact is ProductionMappingFact).Select(record => record.Disposition).Distinct().ShouldContainOnly(GenerationFactDisposition.Conflicted);
    [Fact] void should_be_independent_of_contribution_order() => _reversed.Source.ShouldEqual(_result.Source);
    [Fact] void should_report_the_same_in_either_order() => Describe(_reversed.Diagnostics).ShouldEqual(Describe(_result.Diagnostics));
}
