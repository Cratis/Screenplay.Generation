// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_realization_files_are_absent_or_present : given.a_report_fixture
{
    Dictionary<(ArtifactKind, bool), (GenerationReportResult Absent, GenerationReportResult Present)> _runs = null!;

    void Because()
    {
        _runs = new()
        {
            [(ArtifactKind.Query, true)] = WithAndWithoutFile(ArtifactKind.Query, true),
            [(ArtifactKind.Command, true)] = WithAndWithoutFile(ArtifactKind.Command, true),
            [(ArtifactKind.Command, false)] = WithAndWithoutFile(ArtifactKind.Command, false),
            [(ArtifactKind.Reducer, true)] = WithAndWithoutFile(ArtifactKind.Reducer, true)
        };
    }

    [Theory]
    [InlineData(ArtifactKind.Query, true)]
    [InlineData(ArtifactKind.Command, true)]
    [InlineData(ArtifactKind.Command, false)]
    [InlineData(ArtifactKind.Reducer, true)]
    void should_keep_the_semantic_fingerprint(ArtifactKind kind, bool produces) => Semantic(_runs[(kind, produces)].Present).ShouldEqual(Semantic(_runs[(kind, produces)].Absent));

    [Theory]
    [InlineData(ArtifactKind.Query, true)]
    [InlineData(ArtifactKind.Command, true)]
    [InlineData(ArtifactKind.Command, false)]
    [InlineData(ArtifactKind.Reducer, true)]
    void should_change_the_realization_fingerprint(ArtifactKind kind, bool produces) =>
        (_runs[(kind, produces)].Present.Report!.Fingerprints.Realization != _runs[(kind, produces)].Absent.Report!.Fingerprints.Realization).ShouldBeTrue();

    (GenerationReportResult, GenerationReportResult) WithAndWithoutFile(ArtifactKind kind, bool produces) =>
        (Report(WithFacts(Facts(null, produces))), Report(WithFacts(Facts(kind, produces))));

    GenerationFact[] Facts(ArtifactKind? kind, bool produces) =>
        [.. AllKinds(kind).Where(fact => produces || fact is not RelationshipFact { Definition.Key.Kind: RelationshipKind.Produces })];
}
