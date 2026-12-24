// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_AdapterContributionAdmission;

public class when_admitting_production_mappings : given.a_contribution
{
    [Fact]
    public void should_admit_a_valid_fact()
    {
        var result = AdmitMapping(ProductionMapping());

        Assert.Empty(result.Diagnostics);
        var admitted = Assert.IsType<ProductionMappingFact>(Assert.Single(result.Snapshot!.Facts));
        Assert.Equal("first", Assert.Single(admitted.Definition.Mappings).SourceProperty);
    }

    [Fact]
    public void should_copy_the_mapping_list()
    {
        var mappings = new List<EventPropertyMapping>(ProductionMapping().Definition.Mappings);
        var fact = ProductionMapping() with { Definition = ProductionMapping().Definition with { Mappings = mappings } };

        var result = AdmitMapping(fact);
        mappings.Clear();

        Assert.Single(Assert.IsType<ProductionMappingFact>(Assert.Single(result.Snapshot!.Facts)).Definition.Mappings);
    }

    [Theory]
    [InlineData("kind", AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, "Definition.Production.Kind")]
    [InlineData("source", AdapterContributionAdmissionDiagnosticCode.OwnershipMismatch, "Definition.Production.Source")]
    [InlineData("event-name", AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, "Definition.Mappings[0].EventProperty")]
    [InlineData("source-name", AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, "Definition.Mappings[0].SourceProperty")]
    [InlineData("source-kind", AdapterContributionAdmissionDiagnosticCode.UnknownEnumValue, "Definition.Mappings[0].SourceKind")]
    [InlineData("duplicate", AdapterContributionAdmissionDiagnosticCode.InvalidKindOperand, "Definition.Mappings[1].EventProperty")]
    [InlineData("no-list", AdapterContributionAdmissionDiagnosticCode.NullRequiredCollection, "Definition.Mappings")]
    public void should_refuse_an_invalid_fact(string invalid, AdapterContributionAdmissionDiagnosticCode code, string path)
    {
        var result = AdmitMapping(Invalid(invalid));

        Assert.Contains(result.Diagnostics, _ => _.Code == code && _.Path.EndsWith(path, StringComparison.Ordinal));
    }

    static ProductionMappingFact ProductionMapping() => new()
    {
        Id = Id("production-mapping"),
        Subject = ArtifactSubject,
        Evidence = Evidence(),
        Definition = new()
        {
            Production = new() { Kind = RelationshipKind.Produces, Source = ArtifactSubject, Target = ExternalSubject },
            Mappings = [new() { EventProperty = "name", SourceKind = EventPropertySourceKind.CommandProperty, SourceProperty = "first" }]
        }
    };

    static AdapterContributionAdmissionResult AdmitMapping(ProductionMappingFact fact) =>
        Admit(Descriptor(GenerationFactCapability.ProductionMapping), Contribution([fact]));

    static ProductionMappingFact Invalid(string invalid)
    {
        var fact = ProductionMapping();
        var definition = fact.Definition;
        var mapping = definition.Mappings[0];
        return fact with
        {
            Definition = invalid switch
            {
                "kind" => definition with { Production = definition.Production with { Kind = RelationshipKind.Reads } },
                "source" => definition with { Production = definition.Production with { Source = ExternalSubject } },
                "event-name" => definition with { Mappings = [mapping with { EventProperty = " " }] },
                "source-name" => definition with { Mappings = [mapping with { SourceProperty = string.Empty }] },
                "source-kind" => definition with { Mappings = [mapping with { SourceKind = EventPropertySourceKind.Unknown }] },
                "duplicate" => definition with { Mappings = [mapping, mapping] },
                _ => definition with { Mappings = null! }
            }
        };
    }
}
