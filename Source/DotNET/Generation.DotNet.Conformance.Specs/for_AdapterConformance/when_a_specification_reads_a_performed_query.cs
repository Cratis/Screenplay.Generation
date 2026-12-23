// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.DotNet.Conformance.for_AdapterConformance;

public class when_a_specification_reads_a_performed_query : Specification
{
    const string QuerySource = """
        domain Banking

        module Accounts
          feature Reporting
            slice StateView Figures
              query FindFigures => Figure[]
                description "Reads the available figures"
                performer
                  file ExpectedFindFigures.cs
              readmodel Figure
                figureId String
        """;

    const string SpecificationSource = "\n      specification ReadingFigures\n        then query FindFigures";

    [Theory]
    [InlineData(true, false, "Expected")]
    [InlineData(false, true, "Generated")]
    void should_report_which_side_alone_has_the_specification(bool expectedSpecification, bool generatedSpecification, string side)
    {
        var result = Compare(expectedSpecification, generatedSpecification);
        Assert.True(result.Failures is [{ Kind: AdapterConformanceFailureKind.ModelDifference }], result.Report);
        result.Report.ShouldContain(side);
        result.Report.ShouldContain("ReadingFigures");
    }

    [Fact]
    void should_conform_when_both_sources_have_the_specification()
    {
        var result = Compare(expectedSpecification: true, generatedSpecification: true);
        Assert.True(result.IsConformant, result.Report);
    }

    [Fact]
    void should_report_both_sides_when_a_different_specification_reads_the_same_query()
    {
        var result = Compare(expectedSpecification: true, generatedSpecification: true, "AlternateReading");
        result.Failures.Count(failure => failure.Kind == AdapterConformanceFailureKind.ModelDifference).ShouldEqual(2);
    }

    static AdapterConformanceResult Compare(bool expectedSpecification, bool generatedSpecification, string expectedName = "ReadingFigures")
    {
        var project = AdapterConformanceProject.Create("Banking", new Dictionary<string, string>(StringComparer.Ordinal), []);
        var fixture = new AdapterConformanceFixture
        {
            Name = "Performed query",
            Projects = [project],
            Domain = "Banking",
            ExpectedScreenplay = expectedSpecification
                ? QuerySource + SpecificationSource.Replace("ReadingFigures", expectedName, StringComparison.Ordinal)
                : QuerySource
        };
        return AdapterConformance.Run([DotNetAdapterRegistration.ForLegacy(new ReportingAdapter(generatedSpecification))], [fixture]);
    }

    sealed class ReportingAdapter(bool includeSpecification) : IDotNetScreenplayAdapter
    {
        public AdapterIdentity Identity { get; } = new() { Id = "reporting", Version = "1.0.0" };

        public bool CanAnalyze(DotNetAnalysisContext context) => true;

        public AdapterContribution Analyze(DotNetAnalysisContext context, DotNetAdapterOptions options)
        {
            var query = new ArtifactKey { Subject = new() { Value = "dotnet://Banking/FindFigures" }, Kind = ArtifactKind.Query };
            var readModel = new ArtifactKey { Subject = new() { Value = "dotnet://Banking/Figure" }, Kind = ArtifactKind.ReadModel };
            var evidence = new Evidence { Adapter = Identity, Strength = EvidenceStrength.Exact };
            return new()
            {
                Adapter = Identity,
                Facts =
                [
                    .. Place(query, evidence, "FindFigures.cs", []),
                    .. Place(readModel, evidence, null, [new() { Name = "figureId", Type = new() { Name = "String" } }]),
                    new RelationshipFact
                    {
                        Id = new() { Value = "reporting:returns:Figure" },
                        Subject = query.Subject,
                        Evidence = evidence,
                        Definition = new()
                        {
                            Key = new() { Kind = RelationshipKind.Returns, Source = query.Subject, Target = readModel.Subject },
                            IsCollection = true
                        }
                    },
                    .. includeSpecification ? SpecificationFacts(query, evidence) : []
                ]
            };
        }

        static GenerationFact[] Place(ArtifactKey artifact, Evidence evidence, string? file, PropertyDefinition[] properties) =>
        [
            new ArtifactFact
            {
                Id = new() { Value = $"reporting:artifact:{artifact.Subject.Value}" },
                Subject = artifact.Subject,
                Evidence = evidence,
                Definition = new() { Key = artifact, Name = artifact.Subject.Value.Split('/')[^1], File = file, Properties = properties }
            },
            new ArtifactPlacementFact
            {
                Id = new() { Value = $"reporting:placement:{artifact.Subject.Value}" },
                Subject = artifact.Subject,
                Artifact = artifact,
                Evidence = evidence,
                Placement = new() { Module = "Accounts", Features = ["Reporting"], Slice = "Figures", SliceKind = GenerationSliceKind.StateView }
            }
        ];

        static GenerationFact[] SpecificationFacts(ArtifactKey query, Evidence evidence)
        {
            var scenario = new SpecificationScenarioKey { Scenario = new() { Value = "dotnet://Banking/ReadingFigures" } };
            var step = new SpecificationStepKey { Scenario = scenario, Index = 0 };
            return
            [
                new SpecificationScenarioFact
                {
                    Id = new() { Value = "reporting:specification:ReadingFigures" },
                    Subject = scenario.Scenario,
                    Evidence = evidence,
                    Definition = new() { Key = scenario, Name = "ReadingFigures", TargetArtifact = query, Steps = [step] }
                },
                new SpecificationStepFact
                {
                    Id = new() { Value = "reporting:specification:ReadingFigures:read" },
                    Subject = new() { Value = "dotnet://Banking/ReadingFigures/read" },
                    Evidence = evidence,
                    Definition = new() { Key = step, Phase = SpecificationStepPhase.Then, Kind = SpecificationStepKind.Read, Artifact = query }
                }
            ];
        }
    }
}
