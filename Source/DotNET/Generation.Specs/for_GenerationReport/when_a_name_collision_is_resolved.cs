// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_a_name_collision_is_resolved : given.a_colliding_fixture
{
    GenerationReportResult _colliding = null!;
    GenerationReportResult _resolved = null!;

    void Establish() => _colliding = Report(WithFacts(Colliding()));

    void Because() => _resolved = Report(WithFacts(Colliding(secondName: "Contacts")));

    [Fact]
    void should_give_the_survivor_its_plain_id() =>
        Entries(_resolved, "query").Select(Id).Count(id => id.EndsWith(".All", StringComparison.Ordinal)).ShouldEqual(1);

    [Fact]
    void should_keep_the_unrelated_entries() =>
        Entries(_resolved, "readModel").Select(entry => entry.GetRawText())
            .ShouldEqual(Entries(_colliding, "readModel").Select(entry => entry.GetRawText()));
}
