// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Screenplay.Generation.for_GenerationReport;

public class when_changing_subjects_of_colliding_declarations : given.a_colliding_fixture
{
    GenerationReportResult _original = null!;
    GenerationReportResult _changed = null!;

    void Because()
    {
        _original = Report(WithFacts(Colliding()));
        _changed = Report(WithFacts(Colliding("ZAccounts", "BContacts")));
    }

    [Fact] void should_keep_the_semantic_fingerprint() => Semantic(_changed).ShouldEqual(Semantic(_original));
}
