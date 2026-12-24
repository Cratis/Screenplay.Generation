// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Semantics;

namespace Cratis.Screenplay.Generation.for_ScreenplayDefinitionGenerator.when_mapping_produced_event_properties;

public class with_every_required_property_mapped : given.a_production_to_map
{
    GeneratedScreenplayDefinition _result;
    CompilationResult<SemanticCompilation> _binding;

    void Because()
    {
        _result = Generate([.. Registration(), Mappings(Map("owner", "owner"), Map("name", "name"))]);
        _binding = Bind(_result.Source);
    }

    [Fact] void should_report_nothing() => Describe(_result.Diagnostics).ShouldEqual(string.Empty);
    [Fact] void should_bind_with_the_real_compiler() => Assert.True(_binding.Success, string.Join('\n', _binding.Diagnostics.Select(_ => _.Message)));
    [Fact] void should_write_the_mappings_in_event_property_order() => _result.Source.IndexOf("name = name", StringComparison.Ordinal).ShouldBeLessThan(_result.Source.IndexOf("owner = owner", StringComparison.Ordinal));
    [Fact] void should_lower_the_mapping_fact() => _result.AdapterRun.Facts.Single(record => record.Fact is ProductionMappingFact).Disposition.ShouldEqual(GenerationFactDisposition.Lowered);
}
