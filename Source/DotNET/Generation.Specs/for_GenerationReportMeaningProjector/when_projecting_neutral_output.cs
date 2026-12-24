// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Screenplay.Generation.for_GenerationReport.given;

namespace Cratis.Screenplay.Generation.for_GenerationReportMeaningProjector;

public class when_projecting_neutral_output : conformance_vectors
{
    IReadOnlyDictionary<string, string[]> _omissions = null!;

    void Because() => _omissions = CaseNames.ToDictionary(
        name => name,
        name => GenerationReportMeaningProjector.Project(GenerateReport(name).Definition.Application).Omissions.Select(omission => omission.Id).ToArray(),
        StringComparer.Ordinal);

    [Theory]
    [MemberData(nameof(Cases))]
    void should_omit_nothing(string name) => _omissions[name].ShouldBeEmpty();
}
