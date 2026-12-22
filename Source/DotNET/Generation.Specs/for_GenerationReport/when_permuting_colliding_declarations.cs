// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_permuting_colliding_declarations : given.a_colliding_fixture
{
    GenerationReportResult _forward = null!;
    GenerationReportResult _reverse = null!;

    void Because()
    {
        var facts = Colliding();
        _forward = Report(WithFacts(facts));
        _reverse = Report(WithFacts([.. facts.Reverse()]));
    }

    [Fact] void should_produce_identical_canonical_bytes() => (_forward.Report is not null && _forward.CanonicalBytes.AsSpan().SequenceEqual(_reverse.CanonicalBytes.AsSpan())).ShouldBeTrue();
}
